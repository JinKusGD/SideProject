using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class AddressableJsonLoader
{
    public static async UniTask<T> LoadAsync<T>(string address, CancellationToken cancellationToken)
    {
        AsyncOperationHandle<TextAsset> handle = Addressables.LoadAssetAsync<TextAsset>(address);

        try
        {
            TextAsset textAsset = await handle.ToUniTask(cancellationToken: cancellationToken);
            return JsonConvert.DeserializeObject<T>(textAsset.text);
        }
        finally
        {
            Addressables.Release(handle);
        }
    }
}
