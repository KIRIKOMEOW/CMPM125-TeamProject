using UnityEngine;

internal static class MutedBatchPlayback
{
    // Keep the mixer available to M4 while silencing the test process before scene audio wakes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void PauseOutput()
    {
        if (Application.isBatchMode)
        {
            AudioListener.pause = true;
            Debug.Log("ART_QA_AUDIO MUTED before scene load");
        }
    }
}
