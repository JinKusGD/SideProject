using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class LoadingTipTable
{
    public static readonly LoadingTipTable Empty = new LoadingTipTable(Array.Empty<LoadingTipData>());

    private readonly IReadOnlyList<LoadingTipData> _dataList;

    public LoadingTipTable(IReadOnlyList<LoadingTipData> dataList)
    {
        if (dataList == null)
        {
            _dataList = Array.Empty<LoadingTipData>();
            return;
        }

        List<LoadingTipData> validDataList = new List<LoadingTipData>(dataList.Count);

        for (int i = 0; i < dataList.Count; i++)
        {
            LoadingTipData data = dataList[i];

            if (data == null)
            {
                Debug.LogWarning($"{nameof(LoadingTipTable)}: row [{i}] is null. Skipped.");
                continue;
            }

            if (!data.IsValid)
            {
                Debug.LogWarning($"{nameof(LoadingTipTable)}: row [{i}] has an empty key. Skipped.");
                continue;
            }

            validDataList.Add(data);
        }

        _dataList = validDataList;
    }

    public int Count => _dataList.Count;

    public bool IsEmpty => _dataList.Count == 0;

    public LoadingTipData GetTip(int index)
    {
        if (IsEmpty)
        {
            return null;
        }

        return _dataList[NormalizeIndex(index)];
    }

    public int SelectRandomIndex()
    {
        if (IsEmpty)
        {
            return -1;
        }

        return Random.Range(0, _dataList.Count);
    }

    private int NormalizeIndex(int index)
    {
        int count = _dataList.Count;
        return ((index % count) + count) % count;
    }
}
