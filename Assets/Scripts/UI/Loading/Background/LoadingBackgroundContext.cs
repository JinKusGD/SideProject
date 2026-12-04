public readonly struct LoadingBackgroundContext
{
    public LoadingBackgroundContext(string targetSceneName, int hour)
    {
        TargetSceneName = targetSceneName;
        Hour = hour;
    }

    public string TargetSceneName { get; }

    public int Hour { get; }
}
