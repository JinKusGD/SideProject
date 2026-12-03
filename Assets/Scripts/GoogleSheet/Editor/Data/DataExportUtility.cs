using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;

public static class DataExportUtility
{
    private const string TableFolder = "Assets/Data/Tables/";
    private const string AddressableGroupName = "Data";

    public static string GetAssetPath(string tableName)
    {
        return TableFolder + tableName + SheetExportUtility.JsonExtension;
    }

    public static string NullIfEmpty(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static bool TryParseInt(string text, int defaultValue, string label, string column, List<string> errors, out int value)
    {
        bool isValid = TryParseOptionalInt(text, label, column, errors, out int? parsed);
        value = parsed ?? defaultValue;

        return isValid;
    }

    public static bool TryParseOptionalInt(string text, string label, string column, List<string> errors, out int? value)
    {
        value = null;

        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        if (!int.TryParse(text, out int parsed))
        {
            errors.Add($"{label}: '{column}' must be a whole number or empty, but was '{text}'.");
            return false;
        }

        value = parsed;
        return true;
    }

    public static List<T> ReadRows<T>(string path, string exportMenuPath, List<string> errors)
    {
        if (!File.Exists(path))
        {
            errors.Add($"'{path}' not found. Run {exportMenuPath}.");
            return null;
        }

        try
        {
            return SheetExportUtility.ReadJson<List<T>>(path) ?? new List<T>();
        }
        catch (JsonException exception)
        {
            errors.Add($"'{path}' is not valid JSON. {exception.Message}");
            return null;
        }
    }

    public static List<string> BuildRowLabels(string path, int count)
    {
        string fileName = Path.GetFileName(path);
        List<string> labels = new List<string>(count);

        for (int i = 0; i < count; i++)
        {
            labels.Add($"{fileName} [{i}]");
        }

        return labels;
    }

    public static void WriteRows<T>(string path, List<T> rows)
    {
        SheetExportUtility.WriteJson(path, rows);
    }

    public static void RegisterAddressable(string path, string address, string owner)
    {
        SheetExportUtility.RegisterAddressable(path, address, AddressableGroupName, owner);
    }
}
