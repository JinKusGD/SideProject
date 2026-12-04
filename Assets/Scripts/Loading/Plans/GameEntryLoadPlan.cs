using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;

public sealed class GameEntryLoadPlan : ILoadPlan
{
    private const float WaitSeconds = 5f;

    public string TargetSceneName => SceneNames.Game;

    public string LoadingSceneName => SceneNames.Loading;

    public IReadOnlyList<ILoadStep> CreateSteps()
    {
        List<ILoadStep> steps = new List<ILoadStep>
        {
            new GeneralLoadStep("wait", null, WaitAsync)
        };

        return steps;
    }

    private UniTask WaitAsync(CancellationToken cancellationToken)
    {
        return UniTask.Delay(TimeSpan.FromSeconds(WaitSeconds), ignoreTimeScale: true, cancellationToken: cancellationToken);
    }
}
