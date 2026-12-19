using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Events.Geyser;

/// <summary>
/// The few game fields we need that are not public in the real game assembly (the stripped GameLibs reference publicizes
/// them, the installed game does not). Looked up once by name, so a game update that renames one fails loudly at startup.
/// </summary>
internal static class GameFields
{
    private static readonly FieldInfo? ValueCurrent = AccessTools.Field(typeof(ValuableObject), "dollarValueCurrent");
    private static readonly FieldInfo? ValueOverride = AccessTools.Field(typeof(ValuableObject), "dollarValueOverride");
    private static readonly FieldInfo? CartVolume = AccessTools.Field(typeof(PhysGrabCart), "inCart");
    private static readonly FieldInfo? HaulGoalMax = AccessTools.Field(typeof(RoundDirector), "haulGoalMax");

    private static readonly MethodInfo? DestroyObject = AccessTools.Method(typeof(PhysGrabObjectImpactDetector), "DestroyObject");

    /// <summary>
    /// Destroys a valuable the way the game does when one breaks (break sound and particles, on every client, host only).
    /// Called by reflection because the parameters differ between game versions: every bool is passed as true
    /// (effects on, forced). Returns false if this game version has no such method.
    /// </summary>
    public static bool TryDestroyWithEffects(GameObject valuable)
    {
        var detector = valuable.GetComponentInChildren<PhysGrabObjectImpactDetector>();
        if (detector == null || DestroyObject == null)
        {
            return false;
        }

        ParameterInfo[] parameters = DestroyObject.GetParameters();
        var args = new object[parameters.Length];
        for (int i = 0; i < args.Length; i++)
        {
            args[i] = parameters[i].ParameterType == typeof(bool) ? true : Type.Missing;
        }

        DestroyObject.Invoke(detector, args);
        return true;
    }

    /// <summary>Names of required fields that this game version does not have (empty when all is well).</summary>
    public static string Missing()
    {
        var missing = new System.Collections.Generic.List<string>();
        if (ValueCurrent == null) { missing.Add("ValuableObject.dollarValueCurrent"); }
        if (ValueOverride == null) { missing.Add("ValuableObject.dollarValueOverride"); }
        if (CartVolume == null) { missing.Add("PhysGrabCart.inCart"); }
        if (HaulGoalMax == null) { missing.Add("RoundDirector.haulGoalMax"); }
        return string.Join(", ", missing);
    }

    public static int CurrentValue(ValuableObject valuable) => Convert.ToInt32(ValueCurrent!.GetValue(valuable));

    public static void SetValueOverride(ValuableObject valuable, int value) =>
        ValueOverride!.SetValue(valuable, Convert.ChangeType(value, ValueOverride.FieldType));

    public static int LevelHaulGoalMax(RoundDirector director) => Convert.ToInt32(HaulGoalMax!.GetValue(director));

    /// <summary>The cart's catch volume, or null if it has none.</summary>
    public static Collider? CatchVolume(PhysGrabCart cart) => CartVolume!.GetValue(cart) switch
    {
        Collider c => c,
        Component c => c.GetComponent<Collider>(),
        GameObject g => g.GetComponent<Collider>(),
        _ => null,
    };
}
