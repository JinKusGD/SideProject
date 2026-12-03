using System;
using System.Collections.Generic;

public static class LocalizationExportUtility
{
    private const string BootFolder = "Assets/Resources/";
    private const string MainFolder = "Assets/Localization/Main/";
    private const string AddressableGroupName = "Localization";

    public static string GetBootAssetPath(Language language)
    {
        return BootFolder + LocalizationManager.GetBootResourcesPath(language) + SheetExportUtility.JsonExtension;
    }

    public static string GetMainAssetPath(Language language)
    {
        return MainFolder + LocalizationManager.GetCode(language) + SheetExportUtility.JsonExtension;
    }

    public static HashSet<string> CollectKeys(Language language)
    {
        HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);

        AddKeys(GetBootAssetPath(language), keys);
        AddKeys(GetMainAssetPath(language), keys);

        return keys;
    }

    public static HashSet<string> CollectFallbackKeys()
    {
        return CollectKeys(LocalizationManager.FallbackLanguage);
    }

    public static void WriteBootTable(Language language, Dictionary<string, string> table)
    {
        SheetExportUtility.WriteJson(GetBootAssetPath(language), table);
    }

    public static void WriteMainTable(Language language, Dictionary<string, string> table)
    {
        SheetExportUtility.WriteJson(GetMainAssetPath(language), table);
    }

    public static void RegisterMainAddressables(Language[] languages, string owner)
    {
        List<(string Path, string Address)> assets = new List<(string Path, string Address)>();

        foreach (Language language in languages)
        {
            assets.Add((GetMainAssetPath(language), LocalizationManager.GetMainAddress(language)));
        }

        SheetExportUtility.RegisterAddressables(assets, AddressableGroupName, owner);
    }

    private static void AddKeys(string path, HashSet<string> keys)
    {
        Dictionary<string, string> table = SheetExportUtility.ReadJson<Dictionary<string, string>>(path);

        if (table != null)
        {
            keys.UnionWith(table.Keys);
        }
    }
}
