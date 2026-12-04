using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class LoadingBackgroundTable
{
    public static readonly LoadingBackgroundTable Empty = new LoadingBackgroundTable(Array.Empty<LoadingBackgroundData>());

    private readonly IReadOnlyList<LoadingBackgroundData> _dataList;

    public LoadingBackgroundTable(IReadOnlyList<LoadingBackgroundData> dataList)
    {
        if (dataList == null)
        {
            _dataList = Array.Empty<LoadingBackgroundData>();
            return;
        }

        List<LoadingBackgroundData> validDataList = new List<LoadingBackgroundData>(dataList.Count);

        for (int i = 0; i < dataList.Count; i++)
        {
            LoadingBackgroundData data = dataList[i];

            if (data == null)
            {
                Debug.LogWarning($"{nameof(LoadingBackgroundTable)}: row [{i}] is null. Skipped.");
                continue;
            }

            validDataList.Add(data);
        }

        _dataList = validDataList;
    }

    public string SelectSpriteAddress(LoadingBackgroundContext context)
    {
        List<string> candidates = new List<string>();
        int bestPriority = int.MinValue;

        foreach (LoadingBackgroundData data in _dataList)
        {
            if (!data.Matches(context))
            {
                continue;
            }

            if (data.Priority > bestPriority)
            {
                bestPriority = data.Priority;
                candidates.Clear();
                candidates.Add(data.SpriteAddress);
            }
            else if (data.Priority == bestPriority)
            {
                candidates.Add(data.SpriteAddress);
            }
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[Random.Range(0, candidates.Count)];
    }
}
