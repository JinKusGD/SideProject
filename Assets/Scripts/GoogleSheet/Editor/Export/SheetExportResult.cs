using System.Collections.Generic;
using UnityEngine;

public sealed class SheetExportResult
{
    public List<string> Errors { get; } = new List<string>();

    public List<string> Warnings { get; } = new List<string>();

    public bool HasErrors => Errors.Count > 0;

    public void Log(string owner)
    {
        foreach (string warning in Warnings)
        {
            Debug.LogWarning($"{owner}: {warning}");
        }

        foreach (string error in Errors)
        {
            Debug.LogError($"{owner}: {error}");
        }
    }
}
