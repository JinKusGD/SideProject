using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

public static class DataManager
{
    public const string LoadingBackgroundAddress = "Data/LoadingBackground";
    public const string LoadingTipAddress = "Data/LoadingTip";

    public static bool IsLoaded { get; private set; }

    public static LoadingBackgroundTable LoadingBackground { get; private set; } = LoadingBackgroundTable.Empty;

    public static LoadingTipTable LoadingTip { get; private set; } = LoadingTipTable.Empty;

    public static async UniTask LoadAllAsync(CancellationToken cancellationToken)
    {
        if (IsLoaded)
        {
            return;
        }

        (LoadingBackgroundData[] loadingBackgroundDatas, LoadingTipData[] loadingTipDatas) = await UniTask.WhenAll(
            LoadRowsAsync<LoadingBackgroundData>(LoadingBackgroundAddress, cancellationToken),
            LoadRowsAsync<LoadingTipData>(LoadingTipAddress, cancellationToken));

        LoadingBackground = new LoadingBackgroundTable(loadingBackgroundDatas);
        LoadingTip = new LoadingTipTable(loadingTipDatas);
        IsLoaded = true;
    }

    private static async UniTask<T[]> LoadRowsAsync<T>(string address, CancellationToken cancellationToken)
    {
        T[] rows = await AddressableJsonLoader.LoadAsync<T[]>(address, cancellationToken);

        return rows ?? Array.Empty<T>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        IsLoaded = false;
        LoadingBackground = LoadingBackgroundTable.Empty;
        LoadingTip = LoadingTipTable.Empty;
    }
}
