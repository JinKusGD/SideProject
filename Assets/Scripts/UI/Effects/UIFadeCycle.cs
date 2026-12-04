using DG.Tweening;
using System;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UIFadeCycle : MonoBehaviour
{
    [SerializeField] private float _holdDuration = 6f;
    [SerializeField] private float _fadeDuration = 0.3f;

    private CanvasGroup _canvasGroup;
    private Sequence _cycleSequence;

    public event Action FadedOut;

    private CanvasGroup CanvasGroup
    {
        get
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
            }

            return _canvasGroup;
        }
    }

    private void OnDisable()
    {
        Stop();
    }

    public void Play()
    {
        Stop();

        _cycleSequence = DOTween.Sequence().SetLoops(-1).SetUpdate(true).SetLink(gameObject);
        _cycleSequence.AppendInterval(_holdDuration);
        _cycleSequence.Append(CanvasGroup.DOFade(0f, _fadeDuration));
        _cycleSequence.AppendCallback(NotifyFadedOut);
        _cycleSequence.Append(CanvasGroup.DOFade(1f, _fadeDuration));
    }

    public void Stop()
    {
        _cycleSequence?.Kill();
        _cycleSequence = null;

        CanvasGroup.alpha = 1f;
    }

    private void NotifyFadedOut()
    {
        FadedOut?.Invoke();
    }
}
