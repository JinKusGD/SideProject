using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public static class LocalizationExporter
{
    private const string ExportMenuPath = "Tools/Localization/Export Json From Google Sheet";
    private const string TabName = "Localization";

    private const string KeysFilePath = "Assets/Scripts/Localization/LocalizationKeys.cs";

    private const string KeyColumnName = "Key";
    private const string GroupColumnName = "Group";

    private static readonly Regex KeyPattern = new Regex("^[A-Z][A-Z0-9_]*$");

    private static readonly Regex PlaceholderPattern = new Regex(@"\{(\d+)(?:[^}]*)\}");

    private static UnityWebRequest _request;

    [MenuItem(ExportMenuPath)]
    private static void Export()
    {
        if (_request != null)
        {
            Debug.LogWarning($"{nameof(LocalizationExporter)}: export is already in progress.");
            return;
        }

        if (!GoogleSheetSettings.TryGetCsvUrl(TabName, nameof(LocalizationExporter), out string csvUrl))
        {
            return;
        }

        _request = UnityWebRequest.Get(csvUrl);
        _request.SendWebRequest();

        EditorApplication.update += PollRequest;
    }

    private static void PollRequest()
    {
        if (!_request.isDone)
        {
            EditorUtility.DisplayProgressBar("Localization", "Downloading Google Sheet...", _request.downloadProgress);
            return;
        }

        EditorApplication.update -= PollRequest;
        EditorUtility.ClearProgressBar();

        try
        {
            if (SheetExportUtility.TryGetCsv(_request, TabName, nameof(LocalizationExporter), out string csv))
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
        List<List<string>> rows = CsvParser.Parse(csv);
        SheetExportResult result = new SheetExportResult();
        List<string> errors = result.Errors;
        List<string> warnings = result.Warnings;

        if (rows.Count == 0)
        {
            Debug.LogError($"{nameof(LocalizationExporter)}: the sheet is empty.");
            return;
        }

        List<string> header = rows[0];

        int keyColumn = SheetExportUtility.FindColumn(header, KeyColumnName);
        int groupColumn = SheetExportUtility.FindColumn(header, GroupColumnName);

        LocalizationGroup[] groups = (LocalizationGroup[])Enum.GetValues(typeof(LocalizationGroup));
        Language[] languages = (Language[])Enum.GetValues(typeof(Language));

        Dictionary<Language, int> languageColumns = new Dictionary<Language, int>();

        if (keyColumn < 0)
        {
            errors.Add($"header has no '{KeyColumnName}' column.");
        }

        foreach (Language language in languages)
        {
            string code = LocalizationManager.GetCode(language);
            int column = SheetExportUtility.FindColumn(header, code);

            if (column < 0)
            {
                errors.Add($"header has no '{code}' column.");
                continue;
            }

            languageColumns[language] = column;
        }

        if (errors.Count > 0)
        {
            LogResult(result);
            return;
        }

        Dictionary<LocalizationGroup, Dictionary<Language, Dictionary<string, string>>> tables = new Dictionary<LocalizationGroup, Dictionary<Language, Dictionary<string, string>>>();
        Dictionary<LocalizationGroup, int> keyCounts = new Dictionary<LocalizationGroup, int>();

        HashSet<string> keys = new HashSet<string>();
        List<string> orderedKeys = new List<string>();

        foreach (LocalizationGroup group in groups)
        {
            tables[group] = new Dictionary<Language, Dictionary<string, string>>();
            keyCounts[group] = 0;

            foreach (Language language in languages)
            {
                tables[group][language] = new Dictionary<string, string>();
            }
        }

        for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            List<string> row = rows[rowIndex];
            string key = SheetExportUtility.GetCell(row, keyColumn).Trim();

            int sheetRow = rowIndex + 1;

            if (key.Length == 0 || SheetExportUtility.IsComment(key))
            {
                continue;
            }

            if (!KeyPattern.IsMatch(key))
            {
                errors.Add($"row {sheetRow}: key '{key}' must use only A-Z, 0-9 and '_' and start with a letter.");
                continue;
            }

            if (!keys.Add(key))
            {
                errors.Add($"row {sheetRow}: duplicate key '{key}'.");
                continue;
            }

            string groupText = groupColumn < 0 ? string.Empty : SheetExportUtility.GetCell(row, groupColumn).Trim();

            if (!TryParseGroup(groupText, out LocalizationGroup rowGroup))
            {
                errors.Add($"row {sheetRow}: '{key}' has unknown group '{groupText}'. Use {string.Join(", ", Enum.GetNames(typeof(LocalizationGroup)))} or leave it empty for {LocalizationGroup.Main}.");
                continue;
            }

            orderedKeys.Add(key);
            keyCounts[rowGroup]++;

            string fallbackValue = SheetExportUtility.GetCell(row, languageColumns[LocalizationManager.FallbackLanguage]);

            foreach (Language language in languages)
            {
                string value = SheetExportUtility.GetCell(row, languageColumns[language]);
                string code = LocalizationManager.GetCode(language);

                if (value.Length == 0)
                {
                    if (language == LocalizationManager.FallbackLanguage)
                    {
                        errors.Add($"row {sheetRow}: '{key}' has no '{code}' text.");
                    }
                    else
                    {
                        warnings.Add($"row {sheetRow}: '{key}' has no '{code}' translation. '{LocalizationManager.GetCode(LocalizationManager.FallbackLanguage)}' will be shown.");
                    }

                    continue;
                }

                if (language != LocalizationManager.FallbackLanguage && !HasSamePlaceholders(fallbackValue, value))
                {
                    warnings.Add($"row {sheetRow}: '{key}' placeholders differ between '{LocalizationManager.GetCode(LocalizationManager.FallbackLanguage)}' and '{code}'.");
                }

                tables[rowGroup][language][key] = value;
            }
        }

        string keysSource = BuildKeysSource(orderedKeys, errors);

        if (errors.Count > 0)
        {
            LogResult(result);
            return;
        }

        foreach (Language language in languages)
        {
            LocalizationExportUtility.WriteBootTable(language, tables[LocalizationGroup.Boot][language]);
            LocalizationExportUtility.WriteMainTable(language, tables[LocalizationGroup.Main][language]);
        }

        SheetExportUtility.WriteIfChanged(KeysFilePath, keysSource);

        LocalizationExportUtility.RegisterMainAddressables(languages, nameof(LocalizationExporter));

        LogResult(result);
        Debug.Log($"{nameof(LocalizationExporter)}: exported {orderedKeys.Count} keys (Boot {keyCounts[LocalizationGroup.Boot]}, Main {keyCounts[LocalizationGroup.Main]}) for {languages.Length} languages.");
    }

    private static bool TryParseGroup(string text, out LocalizationGroup group)
    {
        if (text.Length == 0)
        {
            group = LocalizationGroup.Main;
            return true;
        }

        return Enum.TryParse(text, true, out group) && Enum.IsDefined(typeof(LocalizationGroup), group);
    }

    private static bool HasSamePlaceholders(string source, string translation)
    {
        HashSet<string> sourcePlaceholders = CollectPlaceholders(source);
        HashSet<string> translationPlaceholders = CollectPlaceholders(translation);

        return sourcePlaceholders.SetEquals(translationPlaceholders);
    }

    private static HashSet<string> CollectPlaceholders(string text)
    {
        HashSet<string> placeholders = new HashSet<string>();

        foreach (Match match in PlaceholderPattern.Matches(text))
        {
            placeholders.Add(match.Groups[1].Value);
        }

        return placeholders;
    }

    private static string BuildKeysSource(List<string> keys, List<string> errors)
    {
        StringBuilder builder = new StringBuilder();
        Dictionary<string, string> keysByConstName = new Dictionary<string, string>();


        builder.AppendLine("public static class LocalizationKeys");
        builder.AppendLine("{");

        foreach (string key in keys)
        {
            string constName = ToPascalCase(key);

            if (keysByConstName.TryGetValue(constName, out string existingKey))
            {
                errors.Add($"keys '{existingKey}' and '{key}' both become '{constName}'.");
                continue;
            }

            keysByConstName[constName] = key;
            builder.AppendLine($"    public const string {constName} = \"{key}\";");
        }

        builder.AppendLine("}");

        return builder.ToString();
    }

    private static string ToPascalCase(string key)
    {
        StringBuilder builder = new StringBuilder();

        foreach (string word in key.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries))
        {
            builder.Append(char.ToUpperInvariant(word[0]));
            builder.Append(word.Substring(1).ToLowerInvariant());
        }

        return builder.ToString();
    }

    private static void LogResult(SheetExportResult result)
    {
        result.Log(nameof(LocalizationExporter));

        if (result.HasErrors)
        {
            Debug.LogError($"{nameof(LocalizationExporter)}: export canceled. Fix {result.Errors.Count} error(s) in the sheet. No files were written.");
        }
    }
}
