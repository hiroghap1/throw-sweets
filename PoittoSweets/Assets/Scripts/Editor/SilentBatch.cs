using UnityEngine;

/// <summary>
/// 画面を出さない自動テスト・計測（-batchmode）では、パソコンから音を出さない。
/// AudioSource は普段どおり動くので、音の回数や曲の切り替えの確認には影響しない。
/// </summary>
public static class SilentBatch
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Mute()
    {
        if (Application.isBatchMode) AudioListener.volume = 0f;
    }
}
