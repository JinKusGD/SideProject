using Newtonsoft.Json;
using UnityEngine.Scripting;

public sealed class LoadingTipData
{
    [Preserve]
    [JsonConstructor]
    public LoadingTipData(string titleKey, string descriptionKey)
    {
        TitleKey = titleKey;
        DescriptionKey = descriptionKey;
    }

    public string TitleKey { get; }

    public string DescriptionKey { get; }

    [JsonIgnore]
    public bool HasTitleKey
    {
        get
        {
            bool hasTitleKey = !string.IsNullOrWhiteSpace(TitleKey);
            return hasTitleKey;
        }
    }

    [JsonIgnore]
    public bool HasDescriptionKey
    {
        get
        {
            bool hasDescriptionKey = !string.IsNullOrWhiteSpace(DescriptionKey);
            return hasDescriptionKey;
        }
    }

    [JsonIgnore]
    public bool IsValid
    {
        get
        {
            bool isValid = HasTitleKey && HasDescriptionKey;
            return isValid;
        }
    }
}
