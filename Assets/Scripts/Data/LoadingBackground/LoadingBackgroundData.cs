using Newtonsoft.Json;
using System;
using UnityEngine.Scripting;

public sealed class LoadingBackgroundData
{
    public const int MinHour = 0;
    public const int MaxHour = 23;

    private const int HoursPerDay = MaxHour + 1;

    [Preserve]
    [JsonConstructor]
    public LoadingBackgroundData(string spriteAddress, int priority, string targetSceneName, int? startHour, int? endHour)
    {
        SpriteAddress = spriteAddress;
        Priority = priority;
        TargetSceneName = targetSceneName;
        StartHour = startHour;
        EndHour = endHour;
    }

    public string SpriteAddress { get; }

    public int Priority { get; }

    public string TargetSceneName { get; }

    public int? StartHour { get; }

    public int? EndHour { get; }

    [JsonIgnore]
    public bool HasSpriteAddress
    {
        get
        {
            bool hasSpriteAddress = !string.IsNullOrWhiteSpace(SpriteAddress);
            return hasSpriteAddress;
        }
    }

    [JsonIgnore]
    public bool HasTargetScene
    {
        get
        {
            bool hasTargetScene = !string.IsNullOrWhiteSpace(TargetSceneName);
            return hasTargetScene;
        }
    }

    [JsonIgnore]
    public bool HasTimeRange
    {
        get
        {
            bool hasTimeRange = StartHour.HasValue && EndHour.HasValue;
            return hasTimeRange;
        }
    }

    public bool Matches(LoadingBackgroundContext context)
    {
        if (!HasSpriteAddress)
        {
            return false;
        }

        return MatchesScene(context.TargetSceneName) && MatchesTime(context.Hour);
    }

    public static bool IsValidHour(int hour)
    {
        return hour >= MinHour && hour <= MaxHour;
    }

    private bool MatchesScene(string targetSceneName)
    {
        if (!HasTargetScene)
        {
            return true;
        }

        return string.Equals(TargetSceneName, targetSceneName, StringComparison.Ordinal);
    }

    private bool MatchesTime(int hour)
    {
        if (!HasTimeRange)
        {
            return true;
        }

        return IsInTimeRange(NormalizeHour(hour), StartHour.Value, EndHour.Value);
    }

    private static bool IsInTimeRange(int hour, int startHour, int endHour)
    {
        if (startHour <= endHour)
        {
            return hour >= startHour && hour <= endHour;
        }

        return hour >= startHour || hour <= endHour;
    }

    private static int NormalizeHour(int hour)
    {
        return ((hour % HoursPerDay) + HoursPerDay) % HoursPerDay;
    }
}
