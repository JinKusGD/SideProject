using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

public class LoadingUI : MonoBehaviour
{
    [Header("Background")]
    [SerializeField] private LoadingBackgroundUI _background;

    [Header("Status")]
    [SerializeField] private LoadingIndicator _loadingIndicator;

    [Header("Tip")]
    [SerializeField] private LoadingTipUI _loadingTip;

    [Header("Popup")]
    [SerializeField] private LoadingFailurePopup _failurePopup;

    private LoadingSession _session;

    private void Awake()
    {
        if (!HasAllReferences())
        {
            enabled = false;
            return;
        }

        _failurePopup.Hide();
        _background.Apply(CreateBackgroundContext());
    }

    private void Start()
    {
        _session = new LoadingSession();
        SubscribeSession();

        RunLoadingAsync(destroyCancellationToken).Forget();
    }

    private void OnDestroy()
    {
        UnsubscribeSession();
    }

    private bool HasAllReferences()
    {
        bool hasAllReferences = true;

        hasAllReferences &= UnityUtility.CheckReference(_background, nameof(_background), this);
        hasAllReferences &= UnityUtility.CheckReference(_loadingIndicator, nameof(_loadingIndicator), this);
        hasAllReferences &= UnityUtility.CheckReference(_loadingTip, nameof(_loadingTip), this);
        hasAllReferences &= UnityUtility.CheckReference(_failurePopup, nameof(_failurePopup), this);

        if (!hasAllReferences)
        {
            return false;
        }

        hasAllReferences &= _background.HasAllReferences();
        hasAllReferences &= _loadingTip.HasAllReferences();
        hasAllReferences &= _failurePopup.HasAllReferences();

        return hasAllReferences;
    }

    private static LoadingBackgroundContext CreateBackgroundContext()
    {
        ILoadPlan plan = SceneTransition.CurrentPlan;
        string targetSceneName = plan != null ? plan.TargetSceneName : null;

        return new LoadingBackgroundContext(targetSceneName, DateTime.Now.Hour);
    }

    private void SubscribeSession()
    {
        _session.RetryStarted += OnRetryStarted;
        _session.FallingBackToBoot += OnFallingBackToBoot;
        _session.DownloadStarted += OnDownloadStarted;
    }

    private void UnsubscribeSession()
    {
        if (_session == null)
        {
            return;
        }

        _session.RetryStarted -= OnRetryStarted;
        _session.FallingBackToBoot -= OnFallingBackToBoot;
        _session.DownloadStarted -= OnDownloadStarted;
    }

    private async UniTask RunLoadingAsync(CancellationToken cancellationToken)
    {
        LoadResult result = await _session.RunAsync(cancellationToken);

        while (result.Status == LoadResultStatus.Failed)
        {
            bool shouldRetry = await ResolveFailureAsync(result.Failure, cancellationToken);

            if (!shouldRetry)
            {
                return;
            }

            bool isCanceled = await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken).SuppressCancellationThrow();

            if (isCanceled)
            {
                return;
            }

            result = await _session.RunAsync(cancellationToken);
        }

        if (result.Status == LoadResultStatus.DownloadConfirmationRequired)
        {
            DebugUtility.LogError($"{nameof(LoadingUI)}: download steps are not supported here. Move them to {nameof(TitleStartupLoadPlan)}.");
            ShowFailed();
        }
    }

    private async UniTask<bool> ResolveFailureAsync(LoadFailure failure, CancellationToken cancellationToken)
    {
        ShowFailed();

        (bool isCanceled, LoadingFailureChoice choice) = await _failurePopup.ShowAsync(failure, cancellationToken).SuppressCancellationThrow();

        if (isCanceled)
        {
            return false;
        }

        if (choice != LoadingFailureChoice.Retry)
        {
            _session.GiveUp(failure);
            return false;
        }

        ShowLoading();
        return true;
    }

    private void OnRetryStarted(int retryCount, int maxRetryCount)
    {
        ShowLoading();
    }

    private void OnFallingBackToBoot()
    {
        ShowFailed();
    }

    private void OnDownloadStarted()
    {
        ShowLoading();
    }

    private void ShowLoading()
    {
        _loadingIndicator.Show();
    }

    private void ShowFailed()
    {
        _loadingIndicator.Hide();
    }
}
