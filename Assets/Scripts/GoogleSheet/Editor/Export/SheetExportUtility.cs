using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.Networking;

public static class SheetExportUtility
{
    public const string JsonExtension = ".json";

    private const string CommentPrefix = "//";

    private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(false);

    public static bool TryGetCsv(UnityWebRequest request, string tabName, string owner, out string csv)
    {
        csv = null;

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"{owner}: '{tabName}' download failed. {request.error}");
            return false;
        }

        string text = request.downloadHandler.text;

        if (IsHtml(text))
        {
            Debug.LogError($"{owner}: '{tabName}' returned HTML instead of CSV. Share the sheet as 'Anyone with the link - Viewer' and check the gid.");
            return false;
        }

        csv = text;
        return true;
    }

    public static int FindColumn(List<string> header, string name)
    {
        return header.FindIndex(cell => string.Equals(cell.Trim(), name, StringComparison.OrdinalIgnoreCase));
    }

    public static bool TryFindColumns(List<List<string>> rows, string tabName, List<string> errors, out Dictionary<string, int> columns, params string[] names)
    {
        columns = new Dictionary<string, int>();

        if (rows.Count == 0)
        {
            errors.Add($"{tabName}: the tab is empty.");
            return false;
        }

        bool hasAllColumns = true;

        foreach (string name in names)
        {
            int column = FindColumn(rows[0], name);

            if (column < 0)
            {
                errors.Add($"{tabName}: header has no '{name}' column.");
                hasAllColumns = false;
                continue;
            }

            columns[name] = column;
        }

        return hasAllColumns;
    }

    public static string GetCell(List<string> row, int column)
    {
        return column >= 0 && column < row.Count ? row[column] : string.Empty;
    }

    public static string GetTrimmedCell(List<string> row, int column)
    {
        return GetCell(row, column).Trim();
    }

    public static bool IsComment(string cell)
    {
        return cell.StartsWith(CommentPrefix, StringComparison.Ordinal);
    }

    public static bool IsSkippedRow(List<string> row)
    {
        return row.TrueForAll(string.IsNullOrWhiteSpace) || IsComment(GetTrimmedCell(row, 0));
    }

    public static T ReadJson<T>(string path)
    {
        if (!File.Exists(path))
        {
            return default;
        }

        return JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
    }

    public static void WriteJson<T>(string path, T value)
    {
        WriteIfChanged(path, JsonConvert.SerializeObject(value, Formatting.Indented));
    }

    public static void WriteIfChanged(string path, string content)
    {
        string normalized = NormalizeLineEndings(content);

        if (File.Exists(path) && NormalizeLineEndings(File.ReadAllText(path)) == normalized)
        {
            return;
        }

        string directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, normalized, Utf8WithoutBom);
    }

    public static void RegisterAddressable(string path, string address, string groupName, string owner)
    {
        RegisterAddressables(new[] { (path, address) }, groupName, owner);
    }

    public static void RegisterAddressables(IEnumerable<(string Path, string Address)> assets, string groupName, string owner)
    {
        AssetDatabase.Refresh();

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        AddressableAssetGroup group = GetOrCreateGroup(settings, groupName);

        foreach ((string path, string address) in assets)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);

            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogError($"{owner}: '{path}' is not imported. Addressable entry was not created.");
                continue;
            }

            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
            entry.SetAddress(address, false);
        }

        settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
        AssetDatabase.SaveAssets();
    }

    private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string groupName)
    {
        AddressableAssetGroup group = settings.FindGroup(groupName);

        if (group != null)
        {
            return group;
        }

        return settings.CreateGroup(groupName, false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
    }

    private static bool IsHtml(string text)
    {
        return text.TrimStart().StartsWith("<", StringComparison.Ordinal);
    }

    private static string NormalizeLineEndings(string text)
    {
        return text.Replace("\r\n", "\n");
    }
}
