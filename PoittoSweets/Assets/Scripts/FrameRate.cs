#if !UNITY_EDITOR
using UnityEngine;

/// <summary>画面を毎秒 60 回描く。Unity のスマホでの既定は 30 回で、お菓子の動きがカクついて見える。</summary>
public static class FrameRate
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() => Application.targetFrameRate = 60;
}
#endif
