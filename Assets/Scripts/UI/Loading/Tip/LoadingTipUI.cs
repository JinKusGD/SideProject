using UnityEngine;

public class LoadingTipUI : UIBase
{
    [SerializeField] private LocalizedText _titleText;
    [SerializeField] private LocalizedText _descriptionText;
    [SerializeField] private UIFadeCycle _fadeCycle;

    private int _currentIndex;

    private static LoadingTipTable Tips => DataManager.LoadingTip;

    private static bool HasTips => !Tips.IsEmpty;

    private bool CanPlay => HasTips && _titleText != null && _descriptionText != null && _fadeCycle != null;

    public bool HasAllReferences()
    {
        bool hasAllReferences = true;

        hasAllReferences &= UnityUtility.CheckReference(_titleText, nameof(_titleText), this);
        hasAllReferences &= UnityUtility.CheckReference(_descriptionText, nameof(_descriptionText), this);
        hasAllReferences &= UnityUtility.CheckReference(_fadeCycle, nameof(_fadeCycle), this);

        return hasAllReferences;
    }

    private void Awake()
    {
        if (!HasTips)
        {
            DebugUtility.LogWarning($"{nameof(LoadingTipUI)}: tip table is empty or not loaded. Hiding the tip panel.");
            gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (!CanPlay)
        {
            return;
        }

        _currentIndex = Tips.SelectRandomIndex();
        ApplyTip(Tips.GetTip(_currentIndex));

        if (Tips.Count > 1)
        {
            _fadeCycle.FadedOut += ShowNextTip;
            _fadeCycle.Play();
        }
    }

    private void OnDisable()
    {
        if (_fadeCycle == null)
        {
            return;
        }

        _fadeCycle.FadedOut -= ShowNextTip;
        _fadeCycle.Stop();
    }

    private void ShowNextTip()
    {
        _currentIndex = (_currentIndex + 1) % Tips.Count;
        ApplyTip(Tips.GetTip(_currentIndex));
    }

    private void ApplyTip(LoadingTipData tip)
    {
        _titleText.SetKey(tip.TitleKey);
        _descriptionText.SetKey(tip.DescriptionKey);
    }
}
