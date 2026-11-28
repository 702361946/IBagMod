using System;
using System.IO;
using BepInEx;
using JetBrains.Annotations;

namespace IBagMod.CIF;

public static class PluginPath
{
    private static readonly string RootPath = InitRootPath();
    public static readonly string ModPath = InitModPath();

    private static string InitRootPath()
    {
        var dllPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
        var dllDir = Path.GetDirectoryName(dllPath) ?? Paths.PluginPath;
        return Path.GetFullPath(dllDir);
    }
    
    private static string InitModPath()
    {
        return Path.Combine(RootPath, "Mod");
    }

    public static bool GetModFilePath(
        string modPath,
        string modFilePath,
        [CanBeNull] out string filePath
    )
    {
        filePath = null;

        if (string.IsNullOrWhiteSpace(modPath) || string.IsNullOrWhiteSpace(modFilePath))
        {
            return false;
        }

        // Absolute path and illegal path checking
        if (Path.IsPathRooted(modFilePath) || modFilePath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return false;
        }

        string rootPath;
        string tFilePath;
        try
        {
            rootPath = Path.GetFullPath(modPath);
            tFilePath = Path.GetFullPath(Path.Combine(rootPath, modFilePath));
        }
        catch (Exception)
        {
            return false;
        }

        var rootPrefix = rootPath.EndsWith(
            Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal
        ) ? rootPath : rootPath + Path.DirectorySeparatorChar;

        // Path traversal check
        if (!tFilePath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!File.Exists(tFilePath))
        {
            return false;
        }

        filePath = tFilePath;
        return true;
    }
}