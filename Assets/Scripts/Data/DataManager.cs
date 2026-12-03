using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

public static class DataManager
{
    public const string LoadingBackgroundAddress = "Data/LoadingBackground";

    public static bool IsLoaded { get; private set; }

    public static LoadingBackgroundTable LoadingBackground { get; private set; } = LoadingBackgroundTable.Empty;

    public static async UniTask LoadAllAsync(CancellationToken cancellationToken)
    {
        if (IsLoaded)
        {
            return;
        }

        LoadingBackgroundData[] loadingBackgroundDatas = await LoadRowsAsync<LoadingBackgroundData>(LoadingBackgroundAddress, cancellationToken);

        LoadingBackground = new LoadingBackgroundTable(loadingBackgroundDatas);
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
    }
}
