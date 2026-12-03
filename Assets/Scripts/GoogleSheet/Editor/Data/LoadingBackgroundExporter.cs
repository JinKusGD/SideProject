using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.Networking;

public static class LoadingBackgroundExporter
{
    private const string Owner = nameof(LoadingBackgroundExporter);

    private const string ExportMenuPath = "Tools/Data/Loading Background/Export From Google Sheet";
    private const string ValidateMenuPath = "Tools/Data/Loading Background/Validate JSON File";

    private const string TabName = "LoadingBackground";
    private static readonly string AssetPath = DataExportUtility.GetAssetPath(TabName);

    private const string SpriteAddressColumn = "SpriteAddress";
    private const string PriorityColumn = "Priority";
    private const string TargetSceneNameColumn = "TargetSceneName";
    private const string StartHourColumn = "StartHour";
    private const string EndHourColumn = "EndHour";

    private const int DefaultPriority = 0;

    private static readonly string[] RequiredColumns = { SpriteAddressColumn, PriorityColumn, TargetSceneNameColumn, StartHourColumn, EndHourColumn };

    private static UnityWebRequest _request;

    [MenuItem(ExportMenuPath)]
    private static void ExportFromSheet()
    {
        if (_request != null)
        {
            Debug.LogWarning($"{Owner}: export is already in progress.");
            return;
        }

        if (!GoogleSheetSettings.TryGetCsvUrl(TabName, Owner, out string csvUrl))
        {
            return;
        }

        _request = UnityWebRequest.Get(csvUrl);
        _request.SendWebRequest();

        EditorApplication.update += PollRequest;
    }

    [MenuItem(ValidateMenuPath)]
    private static void ValidateJsonFile()
    {
        SheetExportResult result = new SheetExportResult();
        List<LoadingBackgroundData> dataList = DataExportUtility.ReadRows<LoadingBackgroundData>(AssetPath, ExportMenuPath, result.Errors);

        if (dataList != null)
        {
            Validate(dataList, DataExportUtility.BuildRowLabels(AssetPath, dataList.Count), result);
        }

        result.Log(Owner);

        if (result.HasErrors)
        {
            Debug.LogError($"{Owner}: JSON file is invalid. Not registered to Addressables.");
            return;
        }

        Register();
        Debug.Log($"{Owner}: JSON file is valid and registered. ({dataList.Count} rows)");
    }

    private static void PollRequest()
    {
        if (!_request.isDone)
        {
            EditorUtility.DisplayProgressBar(TabName, "Downloading Google Sheet...", _request.downloadProgress);
            return;
        }

        EditorApplication.update -= PollRequest;
        EditorUtility.ClearProgressBar();

        try
        {
            if (SheetExportUtility.TryGetCsv(_request, TabName, Owner, out string csv))
            {
                ExportFromCsv(csv);
            }
        }
        finally
        {
            _request.Dispose();
            _request = null;
        }
    }

    private static void ExportFromCsv(string csv)
    {
        SheetExportResult result = new SheetExportResult();
        List<string> labels = new List<string>();

        List<LoadingBackgroundData> dataList = Parse(csv, labels, result.Errors);
        Validate(dataList, labels, result);

        if (result.HasErrors)
        {
            result.Log(Owner);
            Debug.LogError($"{Owner}: export aborted. Fix the sheet and export again.");
            return;
        }

        DataExportUtility.WriteRows(AssetPath, dataList);
        Register();

        result.Log(Owner);
        Debug.Log($"{Owner}: exported {dataList.Count} rows.");
    }

    private static void Register()
    {
        DataExportUtility.RegisterAddressable(AssetPath, DataManager.LoadingBackgroundAddress, Owner);
    }

    private static List<LoadingBackgroundData> Parse(string csv, List<string> labels, List<string> errors)
    {
        List<LoadingBackgroundData> dataList = new List<LoadingBackgroundData>();
        List<List<string>> rows = CsvParser.Parse(csv);

        if (!SheetExportUtility.TryFindColumns(rows, TabName, errors, out Dictionary<string, int> columns, RequiredColumns))
        {
            return dataList;
        }

        for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            List<string> row = rows[rowIndex];

            if (SheetExportUtility.IsSkippedRow(row))
            {
                continue;
            }

            string label = $"{TabName} row {rowIndex + 1}";

            if (TryParseRow(row, columns, label, errors, out LoadingBackgroundData data))
            {
                dataList.Add(data);
                labels.Add(label);
            }
        }

        return dataList;
    }

    private static bool TryParseRow(List<string> row, Dictionary<string, int> columns, string label, List<string> errors, out LoadingBackgroundData data)
    {
        data = null;

        string spriteAddress = GetCell(row, columns, SpriteAddressColumn);
        string targetSceneName = DataExportUtility.NullIfEmpty(GetCell(row, columns, TargetSceneNameColumn));

        bool isValid = true;
        isValid &= DataExportUtility.TryParseInt(GetCell(row, columns, PriorityColumn), DefaultPriority, label, PriorityColumn, errors, out int priority);
        isValid &= DataExportUtility.TryParseOptionalInt(GetCell(row, columns, StartHourColumn), label, StartHourColumn, errors, out int? startHour);
        isValid &= DataExportUtility.TryParseOptionalInt(GetCell(row, columns, EndHourColumn), label, EndHourColumn, errors, out int? endHour);

        if (!isValid)
        {
            return false;
        }

        data = new LoadingBackgroundData(spriteAddress, priority, targetSceneName, startHour, endHour);
        return true;
    }

    private static string GetCell(List<string> row, Dictionary<string, int> columns, string column)
    {
        return SheetExportUtility.GetTrimmedCell(row, columns[column]);
    }

    private static void Validate(List<LoadingBackgroundData> dataList, List<string> labels, SheetExportResult result)
    {
        if (dataList.Count == 0)
        {
            result.Errors.Add($"{TabName} has no rows.");
            return;
        }

        Dictionary<string, AddressableAssetEntry> addressEntries = CollectAddressEntries();
        HashSet<string> sceneNames = CollectSceneNames();

        bool hasDefaultRow = false;

        for (int i = 0; i < dataList.Count; i++)
        {
            LoadingBackgroundData data = dataList[i];
            string label = labels[i];

            if (data == null)
            {
                result.Errors.Add($"{label}: row is empty.");
                continue;
            }

            ValidateSpriteAddress(data, label, addressEntries, result.Errors);
            ValidateScene(data, label, sceneNames, result.Errors);
            ValidateTimeRange(data, label, result.Errors);

            hasDefaultRow |= IsDefaultRow(data);
        }

        if (!hasDefaultRow)
        {
            result.Warnings.Add($"{TabName} has no row without conditions. Some loads may show no background.");
        }
    }

    private static void ValidateSpriteAddress(LoadingBackgroundData data, string label, Dictionary<string, AddressableAssetEntry> addressEntries, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(data.SpriteAddress))
        {
            errors.Add($"{label}: '{SpriteAddressColumn}' is empty.");
            return;
        }

        if (!addressEntries.TryGetValue(data.SpriteAddress, out AddressableAssetEntry addressEntry))
        {
            errors.Add($"{label}: no Addressable asset has the address '{data.SpriteAddress}'.");
            return;
        }

        if (!IsSpriteAsset(addressEntry))
        {
            errors.Add($"{label}: '{data.SpriteAddress}' is a {addressEntry.MainAssetType?.Name ?? "missing asset"}, not a sprite.");
        }
    }

    private static void ValidateScene(LoadingBackgroundData data, string label, HashSet<string> sceneNames, List<string> errors)
    {
        if (data.HasSceneCondition && !sceneNames.Contains(data.TargetSceneName))
        {
            errors.Add($"{label}: '{data.TargetSceneName}' is not in {nameof(SceneNames)}. Use one of: {string.Join(", ", sceneNames)}.");
        }
    }

    private static void ValidateTimeRange(LoadingBackgroundData data, string label, List<string> errors)
    {
        if (data.StartHour.HasValue != data.EndHour.HasValue)
        {
            errors.Add($"{label}: set both '{StartHourColumn}' and '{EndHourColumn}', or leave both empty.");
        }

        ValidateHour(data.StartHour, label, StartHourColumn, errors);
        ValidateHour(data.EndHour, label, EndHourColumn, errors);
    }

    private static void ValidateHour(int? hour, string label, string column, List<string> errors)
    {
        if (hour.HasValue && (hour.Value < LoadingBackgroundData.MinHour || hour.Value > LoadingBackgroundData.MaxHour))
        {
            errors.Add($"{label}: '{column}' must be {LoadingBackgroundData.MinHour}~{LoadingBackgroundData.MaxHour}, but was {hour.Value}.");
        }
    }

    private static bool IsDefaultRow(LoadingBackgroundData data)
    {
        return !data.HasSceneCondition && !data.HasTimeRange;
    }

    private static bool IsSpriteAsset(AddressableAssetEntry entry)
    {
        Type type = entry.MainAssetType;
        return type == typeof(Texture2D) || type == typeof(Sprite);
    }

    private static Dictionary<string, AddressableAssetEntry> CollectAddressEntries()
    {
        Dictionary<string, AddressableAssetEntry> entries = new Dictionary<string, AddressableAssetEntry>(StringComparer.Ordinal);
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;

        if (settings == null)
        {
            return entries;
        }

        foreach (AddressableAssetGroup group in settings.groups)
        {
            if (group == null)
            {
                continue;
            }

            foreach (AddressableAssetEntry entry in group.entries)
            {
                entries[entry.address] = entry;
            }
        }

        return entries;
    }

    private static HashSet<string> CollectSceneNames()
    {
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);

        foreach (FieldInfo field in typeof(SceneNames).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.IsLiteral && field.GetRawConstantValue() is string name)
            {
                names.Add(name);
            }
        }

        return names;
    }
}
