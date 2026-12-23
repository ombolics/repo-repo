using System;
using System.Collections.Generic;

namespace RepoDevTools.Core;

/// <summary>The complete dump as JSON: every curve key (with tangents), every sample, every field.</summary>
public static class BalanceDumpJson
{
    public static string Write(BalanceDump dump)
    {
        if (dump is null)
        {
            throw new ArgumentNullException(nameof(dump));
        }

        var json = new JsonWriter();
        json.BeginObject();
        json.Property("title", dump.Title);

        json.Name("context");
        WriteFields(json, dump.Context);

        json.Name("tables");
        json.BeginArray();
        foreach (DumpTable table in dump.Tables)
        {
            WriteTable(json, table);
        }

        json.EndArray();

        json.Name("components");
        json.BeginArray();
        foreach (ComponentDump component in dump.Components)
        {
            WriteComponent(json, component);
        }

        json.EndArray();

        json.EndObject();
        return json.ToString() + "\n";
    }

    private static void WriteFields(JsonWriter json, IEnumerable<DumpField> fields)
    {
        json.BeginObject();
        foreach (DumpField field in fields)
        {
            json.Property(field.Name, field.Value);
        }

        json.EndObject();
    }

    private static void WriteTable(JsonWriter json, DumpTable table)
    {
        json.BeginObject();
        json.Property("name", table.Name);
        json.Property("description", table.Description);
        json.Property("columns", table.Columns);
        json.Name("rows");
        json.BeginArray();
        foreach (IReadOnlyList<object?> row in table.Rows)
        {
            json.BeginArray(compact: true);
            foreach (object? cell in row)
            {
                json.Value(cell);
            }

            json.EndArray();
        }

        json.EndArray();
        json.EndObject();
    }

    private static void WriteComponent(JsonWriter json, ComponentDump component)
    {
        json.BeginObject();
        json.Property("name", component.Name);
        json.Property("found", component.Found);
        json.Property("note", component.Note);

        json.Name("curves");
        json.BeginArray();
        foreach (CurveDump curve in component.Curves)
        {
            json.BeginObject();
            json.Property("name", curve.Name);
            json.Name("keys");
            json.BeginArray();
            foreach (CurveKey key in curve.Keys)
            {
                json.BeginObject(compact: true);
                json.Property("time", key.Time);
                json.Property("value", key.Value);
                json.Property("inTangent", key.InTangent);
                json.Property("outTangent", key.OutTangent);
                json.EndObject();
            }

            json.EndArray();
            json.Name("samples");
            json.BeginArray(compact: true);
            foreach (CurveSample sample in curve.Samples)
            {
                json.BeginArray();
                json.Value(sample.X);
                json.Value(sample.Y);
                json.EndArray();
            }

            json.EndArray();
            json.EndObject();
        }

        json.EndArray();

        json.Name("fields");
        WriteFields(json, component.Fields);
        json.EndObject();
    }
}
