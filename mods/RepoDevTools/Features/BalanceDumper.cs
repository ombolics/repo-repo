using System;
using System.Collections;
using System.IO;
using BepInEx;
using RepoDevTools.Core;
using UnityEngine;

namespace RepoDevTools.Features;

/// <summary>Writes the balance dump (JSON + Markdown) to <c>BepInEx/RepoDevTools/</c>, one file pair per version and level.</summary>
internal static class BalanceDumper
{
    // RoundDirector computes the quota a fraction of a second after generation; waiting lets the dump include it.
    private const float DelaySeconds = 2f;
    private const string FolderName = "RepoDevTools";

    private static bool _errorLogged;

    public static string Folder => Path.Combine(Paths.BepInExRootPath, FolderName);

    public static void ScheduleDump() => Plugin.Instance.StartCoroutine(DumpAfterDelay());

    public static void DumpNow()
    {
        BalanceDump dump = BalanceCollector.Collect(out string fileBaseName);
        Directory.CreateDirectory(Folder);
        string basePath = Path.Combine(Folder, fileBaseName);
        File.WriteAllText(basePath + ".json", BalanceDumpJson.Write(dump));
        File.WriteAllText(basePath + ".md", BalanceDumpMarkdown.Write(dump));
        Plugin.Log.LogInfo($"Balance dump written: {basePath}.json and .md");
    }

    private static IEnumerator DumpAfterDelay()
    {
        yield return new WaitForSecondsRealtime(DelaySeconds);
        try
        {
            DumpNow();
        }
        catch (Exception e)
        {
            if (!_errorLogged)
            {
                _errorLogged = true;
                Plugin.Log.LogError($"Balance dump failed (logged once): {e}");
            }
        }
    }
}
