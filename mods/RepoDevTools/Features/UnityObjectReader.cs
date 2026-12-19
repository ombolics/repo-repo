using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using RepoDevTools.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RepoDevTools.Features;

/// <summary>
/// Reads curves and plain field values from game objects by reflection. Deliberately not typed: the dump should list
/// whatever fields the running game version has (newer than the GameLibs we compile against, private runtime state
/// included), and a field that a game update removes must drop out of the dump, not break the build.
/// </summary>
internal static class UnityObjectReader
{
    private const BindingFlags InstanceDeclared =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private const int MaxListEntries = 100;

    private static readonly Dictionary<Type, PropertyInfo?> _prefabNameProperties = new Dictionary<Type, PropertyInfo?>();

    /// <summary>Unity-aware null test (a destroyed object is "null"), annotated for nullable analysis.</summary>
    public static bool Exists([NotNullWhen(true)] Object? obj)
    {
        if (obj is null)
        {
            return false;
        }

        return obj != null; // Unity's operator: false for a destroyed object
    }

    /// <summary>Every AnimationCurve (sampled) and every plain field of <paramref name="target"/>.</summary>
    public static ComponentDump ReadComponent(string name, Object? target, string? note = null)
    {
        var dump = new ComponentDump(name) { Note = note };
        if (!Exists(target))
        {
            dump.Found = false;
            return dump;
        }

        foreach (FieldInfo field in InstanceFields(target.GetType()))
        {
            object? raw = SafeGet(field, target);
            if (raw is AnimationCurve curve)
            {
                dump.Curves.Add(ReadCurve(field.Name, curve));
            }
            else if (TryConvert(raw, field.FieldType, out object? value))
            {
                dump.Fields.Add(new DumpField(field.Name, value));
            }
        }

        return dump;
    }

    /// <summary>
    /// One record per asset: <c>name</c>, then its plain fields; fields holding another ScriptableObject are expanded as
    /// <c>field.subField</c> down to <paramref name="nestedDepth"/> levels (e.g. <c>rarityPreset.chance</c>, <c>value.valueMax</c>).
    /// </summary>
    public static List<DumpField> Flatten(Object target, int nestedDepth, ICollection<string>? omit = null)
    {
        var fields = new List<DumpField> { new DumpField("name", target.name) };
        AppendFields(fields, target, string.Empty, nestedDepth, omit);
        return fields;
    }

    public static CurveDump ReadCurve(string name, AnimationCurve curve)
    {
        var keys = new List<CurveKey>();
        foreach (Keyframe key in curve.keys)
        {
            keys.Add(new CurveKey(key.time, key.value, key.inTangent, key.outTangent));
        }

        var samples = new List<CurveSample>();
        foreach (float x in CurveSampling.Grid())
        {
            samples.Add(new CurveSample(x, curve.Evaluate(x)));
        }

        return new CurveDump(name, keys, samples);
    }

    /// <summary>The raw value of a field (any visibility, base classes included), or null if the object or field is missing.</summary>
    public static object? ReadRaw(object? target, string fieldName)
    {
        if (!IsAlive(target))
        {
            return null;
        }

        FieldInfo? field = FindField(target.GetType(), fieldName);
        return field == null ? null : SafeGet(field, target);
    }

    /// <summary>Like <see cref="ReadRaw"/>, converted to a dump value (enums as names, objects as their names).</summary>
    public static object? ReadValue(object? target, string fieldName)
    {
        object? raw = ReadRaw(target, fieldName);
        return raw != null && TryConvert(raw, raw.GetType(), out object? value) ? value : null;
    }

    /// <summary>Instance fields declared by the game type and its game base classes (base first); stops at Unity/Photon types.</summary>
    public static IEnumerable<FieldInfo> InstanceFields(Type type)
    {
        var chain = new List<Type>();
        for (Type? t = type; t != null && t.Assembly == type.Assembly; t = t.BaseType)
        {
            chain.Add(t);
        }

        chain.Reverse();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Type t in chain)
        {
            foreach (FieldInfo field in t.GetFields(InstanceDeclared))
            {
                // Skip compiler-generated backing fields; a name hidden by a derived class is listed once.
                if (!field.Name.StartsWith("<", StringComparison.Ordinal) && seen.Add(field.Name))
                {
                    yield return field;
                }
            }
        }
    }

    /// <summary>A GameObject entry as is; a <c>PrefabRef</c>-like entry through its <c>Prefab</c> property (loads the prefab).</summary>
    public static GameObject? ResolvePrefab(object? entry)
    {
        if (entry is GameObject gameObject)
        {
            return Exists(gameObject) ? gameObject : null;
        }

        if (entry == null)
        {
            return null;
        }

        PropertyInfo? prefab = entry.GetType().GetProperty("Prefab", BindingFlags.Public | BindingFlags.Instance);
        return prefab?.GetValue(entry) as GameObject;
    }

    /// <summary>Short text for one list entry: object name, prefab name, number or enum name.</summary>
    public static string EntryText(object? entry)
    {
        if (entry is null)
        {
            return "null";
        }

        switch (entry)
        {
            case Object unityObject:
                return Exists(unityObject) ? unityObject.name : "null";
            case string text:
                return text;
            case IFormattable formattable:
                return formattable.ToString(null, CultureInfo.InvariantCulture);
        }

        PropertyInfo? prefabName = PrefabNameProperty(entry.GetType());
        if (prefabName != null)
        {
            return prefabName.GetValue(entry) as string ?? "null";
        }

        return entry.GetType().Name;
    }

    private static void AppendFields(List<DumpField> into, object target, string prefix, int nestedDepth, ICollection<string>? omit)
    {
        foreach (FieldInfo field in InstanceFields(target.GetType()))
        {
            if (omit != null && omit.Contains(field.Name))
            {
                continue;
            }

            object? raw = SafeGet(field, target);
            if (!TryConvert(raw, field.FieldType, out object? value))
            {
                continue;
            }

            into.Add(new DumpField(prefix + field.Name, value));
            if (nestedDepth > 0 && raw is ScriptableObject nested && Exists(nested))
            {
                AppendFields(into, nested, prefix + field.Name + ".", nestedDepth - 1, null);
            }
        }
    }

    /// <summary>Keeps what reads well in a table: numbers, bools, strings, enums, object/prefab names and lists of those.</summary>
    private static bool TryConvert(object? raw, Type fieldType, out object? value)
    {
        value = null;
        if (raw == null)
        {
            return fieldType == typeof(string) || typeof(Object).IsAssignableFrom(fieldType);
        }

        switch (raw)
        {
            case AnimationCurve _:
                return false;
            case string _:
            case bool _:
            case decimal _:
                value = raw;
                return true;
            case Enum enumValue:
                value = enumValue.ToString();
                return true;
            case Object unityObject:
                value = Exists(unityObject) ? unityObject.name : null;
                return true;
        }

        Type type = raw.GetType();
        if (type.IsPrimitive)
        {
            value = raw is char c ? c.ToString() : raw;
            return true;
        }

        PropertyInfo? prefabName = PrefabNameProperty(type);
        if (prefabName != null)
        {
            value = prefabName.GetValue(raw) as string;
            return true;
        }

        if (raw is IList list)
        {
            value = ListText(list);
            return true;
        }

        return false; // structs (Vector3, Color, ...), dictionaries, delegates, other classes
    }

    private static string[] ListText(IList list)
    {
        int shown = Math.Min(list.Count, MaxListEntries);
        var items = new List<string>(shown + 1);
        for (int i = 0; i < shown; i++)
        {
            items.Add(EntryText(list[i]));
        }

        if (list.Count > shown)
        {
            items.Add($"... +{list.Count - shown} more");
        }

        return items.ToArray();
    }

    /// <summary>The game's <c>PrefabRef</c> types expose <c>string PrefabName</c>; matched by shape so no game type is named here.</summary>
    private static PropertyInfo? PrefabNameProperty(Type type)
    {
        if (!_prefabNameProperties.TryGetValue(type, out PropertyInfo? property))
        {
            property = type.GetProperty("PrefabName", BindingFlags.Public | BindingFlags.Instance);
            if (property != null && (property.PropertyType != typeof(string) || property.GetIndexParameters().Length != 0))
            {
                property = null;
            }

            _prefabNameProperties[type] = property;
        }

        return property;
    }

    private static FieldInfo? FindField(Type type, string name)
    {
        for (Type? t = type; t != null; t = t.BaseType)
        {
            FieldInfo? field = t.GetField(name, InstanceDeclared);
            if (field != null)
            {
                return field;
            }
        }

        return null;
    }

    private static bool IsAlive([NotNullWhen(true)] object? target)
    {
        if (target is null)
        {
            return false;
        }

        return !(target is Object unityObject) || Exists(unityObject);
    }

    private static object? SafeGet(FieldInfo field, object target)
    {
        try
        {
            return field.GetValue(target);
        }
        catch (Exception)
        {
            return null; // a field that cannot be read just stays out of the dump
        }
    }
}
