using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public static class LoadingTipExporter
{
    private const string Owner = nameof(LoadingTipExporter);

    private const string ExportMenuPath = "Tools/Data/Loading Tip/Export From Google Sheet";
    private const string ValidateMenuPath = "Tools/Data/Loading Tip/Validate JSON File";

    private const string TabName = "LoadingTip";
    private static readonly string AssetPath = DataExportUtility.GetAssetPath(TabName);

    private const string TitleKeyColumn = "TitleKey";
    private const string DescriptionKeyColumn = "DescriptionKey";

    private static readonly string[] RequiredColumns = { TitleKeyColumn, DescriptionKeyColumn };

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
        List<LoadingTipData> dataList = DataExportUtility.ReadRows<LoadingTipData>(AssetPath, ExportMenuPath, result.Errors);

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

        List<LoadingTipData> dataList = Parse(csv, labels, result.Errors);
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
        DataExportUtility.RegisterAddressable(AssetPath, DataManager.LoadingTipAddress, Owner);
    }

    private static List<LoadingTipData> Parse(string csv, List<string> labels, List<string> errors)
    {
        List<LoadingTipData> dataList = new List<LoadingTipData>();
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

            dataList.Add(ParseRow(row, columns));
            labels.Add(label);
        }

        return dataList;
    }

    private static LoadingTipData ParseRow(List<string> row, Dictionary<string, int> columns)
    {
        string titleKey = GetCell(row, columns, TitleKeyColumn);
        string descriptionKey = GetCell(row, columns, DescriptionKeyColumn);

        return new LoadingTipData(titleKey, descriptionKey);
    }

    private static string GetCell(List<string> row, Dictionary<string, int> columns, string column)
    {
        return SheetExportUtility.GetTrimmedCell(row, columns[column]);
    }

    private static void Validate(List<LoadingTipData> dataList, List<string> labels, SheetExportResult result)
    {
        if (dataList.Count == 0)
        {
            result.Warnings.Add($"{TabName} has no rows. The tip panel will be hidden.");
            return;
        }

        HashSet<string> localizationKeys = LocalizationExportUtility.CollectFallbackKeys();

        for (int i = 0; i < dataList.Count; i++)
        {
            LoadingTipData data = dataList[i];
            string label = labels[i];

            if (data == null)
            {
                result.Errors.Add($"{label}: row is empty.");
                continue;
            }

            ValidateLocalizationKey(data.TitleKey, data.HasTitleKey, label, TitleKeyColumn, localizationKeys, result);
            ValidateLocalizationKey(data.DescriptionKey, data.HasDescriptionKey, label, DescriptionKeyColumn, localizationKeys, result);
        }
    }

    private static void ValidateLocalizationKey(string key, bool hasKey, string label, string column, HashSet<string> localizationKeys, SheetExportResult result)
    {
        if (!hasKey)
        {
            result.Errors.Add($"{label}: '{column}' is empty.");
            return;
        }

        if (!localizationKeys.Contains(key))
        {
            result.Warnings.Add($"{label}: localization key '{key}' does not exist. Add it to the localization sheet.");
        }
    }
}
