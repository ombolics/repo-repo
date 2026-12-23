// Decompiles one game assembly into a C# project folder with ICSharpCode.Decompiler (the engine inside ILSpy).
// Built and run by decompile-game.ps1; written in C# 5 so the csc.exe that ships with Windows can compile it.
// Usage: Export <assembly.dll> <outputDir>
using System;
using System.IO;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.CSharp.ProjectDecompiler;
using ICSharpCode.Decompiler.Metadata;

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("usage: Export <assembly.dll> <outputDir>");
            return 2;
        }
        string path = args[0];
        string outDir = args[1];
        Directory.CreateDirectory(outDir);
        var module = new PEFile(path);
        var resolver = new UniversalAssemblyResolver(path, false, module.DetectTargetFrameworkId());
        resolver.AddSearchDirectory(Path.GetDirectoryName(path));
        var settings = new DecompilerSettings(LanguageVersion.Latest);
        settings.ThrowOnAssemblyResolveErrors = false;
        var decompiler = new WholeProjectDecompiler(settings, resolver, null, null, null);
        decompiler.DecompileProject(module, outDir);
        Console.WriteLine("done: " + outDir);
        return 0;
    }
}
