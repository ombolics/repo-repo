using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RepoDevTools.Core;

/// <summary>
/// Minimal JSON writer (netstandard2.1 has no System.Text.Json and the plugin should not depend on the game's Newtonsoft).
/// Pretty-prints with two-space indent; containers opened as "compact" stay on one line, with everything inside them.
/// Non-finite floats are written as the strings "NaN", "Infinity", "-Infinity".
/// </summary>
internal sealed class JsonWriter
{
    private readonly StringBuilder _text = new StringBuilder();
    private readonly Stack<Container> _open = new Stack<Container>();
    private bool _afterName;

    public void BeginObject(bool compact = false) => Begin('{', compact);

    public void EndObject() => End('}');

    public void BeginArray(bool compact = false) => Begin('[', compact);

    public void EndArray() => End(']');

    public void Name(string name)
    {
        BeforeEntry();
        WriteString(name);
        _text.Append(": ");
        _afterName = true;
    }

    public void Property(string name, object? value)
    {
        Name(name);
        Value(value);
    }

    public void Value(object? value)
    {
        if (value != null && DumpValueText.IsSequence(value))
        {
            BeginArray(compact: true);
            foreach (object? item in (IEnumerable)value)
            {
                Value(item);
            }

            EndArray();
            return;
        }

        BeforeValue();
        if (value is null)
        {
            _text.Append("null");
        }
        else if (value is bool b)
        {
            _text.Append(b ? "true" : "false");
        }
        else if (value is string s)
        {
            WriteString(s);
        }
        else if (DumpValueText.IsNumber(value))
        {
            string? nonFinite = DumpValueText.NonFiniteName(value);
            if (nonFinite != null)
            {
                WriteString(nonFinite);
            }
            else
            {
                _text.Append(DumpValueText.Number(value));
            }
        }
        else
        {
            WriteString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        }
    }

    public override string ToString() => _text.ToString();

    private void Begin(char bracket, bool compact)
    {
        BeforeValue();
        _text.Append(bracket);
        bool parentCompact = _open.Count > 0 && _open.Peek().Compact;
        _open.Push(new Container(compact || parentCompact));
    }

    private void End(char bracket)
    {
        Container closing = _open.Pop();
        if (closing.HasEntries && !closing.Compact)
        {
            NewLine();
        }

        _text.Append(bracket);
    }

    private void BeforeValue()
    {
        if (_afterName)
        {
            _afterName = false;
            return;
        }

        if (_open.Count > 0)
        {
            BeforeEntry();
        }
    }

    private void BeforeEntry()
    {
        Container current = _open.Pop();
        if (current.HasEntries)
        {
            _text.Append(current.Compact ? ", " : ",");
        }

        _open.Push(new Container(current.Compact) { HasEntries = true });
        if (!current.Compact)
        {
            NewLine();
        }
    }

    private void NewLine() => _text.Append('\n').Append(' ', _open.Count * 2);

    private void WriteString(string value)
    {
        _text.Append('"');
        foreach (char c in value)
        {
            switch (c)
            {
                case '"':
                    _text.Append("\\\"");
                    break;
                case '\\':
                    _text.Append("\\\\");
                    break;
                case '\n':
                    _text.Append("\\n");
                    break;
                case '\r':
                    _text.Append("\\r");
                    break;
                case '\t':
                    _text.Append("\\t");
                    break;
                default:
                    if (c < ' ')
                    {
                        _text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        _text.Append(c);
                    }

                    break;
            }
        }

        _text.Append('"');
    }

    private struct Container
    {
        public Container(bool compact)
        {
            Compact = compact;
            HasEntries = false;
        }

        public bool Compact { get; }

        public bool HasEntries { get; set; }
    }
}
