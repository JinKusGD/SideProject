using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

public class LoadingBackgroundUI : MonoBehaviour
{
    [SerializeField] private Image _image;
    [SerializeField] private AspectRatioFitter _aspectRatioFitter;

    private AsyncOperationHandle<Sprite> _spriteHandle;

    private void OnDestroy()
    {
        ReleaseSprite();
    }

    public bool HasAllReferences()
    {
        bool hasAllReferences = true;

        hasAllReferences &= UnityUtility.CheckReference(_image, nameof(_image), this);
        hasAllReferences &= UnityUtility.CheckReference(_aspectRatioFitter, nameof(_aspectRatioFitter), this);

        return hasAllReferences;
    }

    public void Apply(LoadingBackgroundContext context)
    {
        string spriteAddress = DataManager.LoadingBackground.SelectSpriteAddress(context);

        if (string.IsNullOrWhiteSpace(spriteAddress))
        {
            DebugUtility.LogWarning($"{nameof(LoadingBackgroundUI)}: no background matched (scene='{context.TargetSceneName}', hour={context.Hour}). Add a row without conditions as the default.");
            return;
        }

        _image.enabled = false;

        ApplyAsync(spriteAddress, destroyCancellationToken).Forget();
    }

    private async UniTaskVoid ApplyAsync(string spriteAddress, CancellationToken cancellationToken)
    {
        ReleaseSprite();

        _spriteHandle = Addressables.LoadAssetAsync<Sprite>(spriteAddress);

        Sprite sprite;

        try
        {
            sprite = await _spriteHandle.ToUniTask(cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            DebugUtility.LogWarning($"{nameof(LoadingBackgroundUI)}: failed to load background '{spriteAddress}'. Run Tools/Data/Loading Background/Validate JSON File.\n{exception}");
            return;
        }

        if (sprite == null)
        {
            return;
        }

        _image.sprite = sprite;
        _aspectRatioFitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        _image.enabled = true;
    }

    private void ReleaseSprite()
    {
        if (!_spriteHandle.IsValid())
        {
            return;
        }

        Addressables.Release(_spriteHandle);
        _spriteHandle = default;
    }
}
