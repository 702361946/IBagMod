using System;
using System.Collections.Generic;
using System.IO;
using IBagMod.CIF.Modules;
using Newtonsoft.Json.Linq;

namespace IBagMod.CIF.Loading;

public static class LoadingModConfig
{
    /// <summary>
    /// <param name="modNameAtModPath"> key: modName, value: modSavePath </param>
    /// <param name="modNameAtModConfig"> key: modName, value: modLoadConfig </param>
    /// </summary>
    /// <returns> flag </returns>
    public static bool ScanAllMod(
        out List<KeyValuePair<string, string>> modNameAtModPath,
        out List<KeyValuePair<string, JObject>> modNameAtModConfig
    )
    {
        modNameAtModPath = [];
        modNameAtModConfig = [];
        
        var modRoot = PluginPath.ModPath;

        if (!Directory.Exists(modRoot))
        {
            Plugin.Logger.LogError($"Invalid path: {modRoot}");
            return false;
        }

        try
        {
            foreach (var modPath in Directory.GetDirectories(modRoot))
            {
                if (!ModValidityCheck(modPath, out var config, out var modName)) continue;

                modNameAtModPath.Add(new KeyValuePair<string, string>(modName, modPath));
                modNameAtModConfig.Add(new KeyValuePair<string, JObject>(modName, config));
            }
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"An error occurred while scanning all mods: {exception}");
            return false;
        }

        return true;
    }

    public static ModModule LoadMod(out bool tryFlag, string modPath, JObject modConfig)
    {
        tryFlag = false;

        var modName = modConfig.GetValue("name", StringComparison.OrdinalIgnoreCase)?.ToString();
        if (string.IsNullOrWhiteSpace(modName))
        {
            return null;
        }

        List<ModItemModule> modItemModules = [];
        if (modConfig.GetValue("ItemConfig") is not JArray itemConfigs)
        {
            tryFlag = true;
            return new ModModule(modName, modConfig, modItemModules);
        }

        foreach (var itemConfig in itemConfigs)
        {
            if (!PluginPath.GetModFilePath(modPath, itemConfig.ToString(), out var fullPath))
            {
                Plugin.Logger.LogWarning($"Invalid ItemConfig path: {itemConfig}");
                continue;
            }

            try
            {
                var modules = LoadingItemConfig.LoadingItemModule(fullPath);
                if (modules is not null)
                {
                    modItemModules.AddRange(modules);
                }
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Failed to load item config, error: {e}");
            }
        }

        tryFlag = true;
        return new ModModule(modName, modConfig, modItemModules);
    }

    private static bool ModValidityCheck(string modPath, out JObject config, out string modName)
    {
        config = LoadModConfigJson(out var flag, modPath);
        if (!flag)
        {
            modName = null;
            return false;
        }

        modName = config.GetValue("name", StringComparison.OrdinalIgnoreCase)?.ToString();
        if (!string.IsNullOrWhiteSpace(modName))
        {
            return true;
        }

        Plugin.Logger.LogWarning($"No key \"name\" or The value of name is invalid, modpath: {modPath}");
        return false;
    }

    private static JObject LoadModConfigJson(out bool flag, string modPath)
    {
        flag = false;

        if (!PluginPath.GetModFilePath(modPath, "config.json", out var configPath))
        {
            return null;
        }

        try
        {
            var result = JObject.Parse(File.ReadAllText(configPath!));
            flag = true;
            return result;
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError(exception);
            return null;
        }
    }
}
