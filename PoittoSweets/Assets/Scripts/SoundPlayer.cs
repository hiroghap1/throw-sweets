using UnityEngine;

/// <summary>効果音の再生窓口。シーンに無くても（テストなど）呼び出し側はそのまま動く。</summary>
public class SoundPlayer : MonoBehaviour
{
    private static SoundPlayer instance;

    public AudioClip throwClip;
    public AudioClip landClip;
    [Tooltip("合成音。先頭がティア 2（できあがるお菓子）")]
    public AudioClip[] mergeClips;
    public AudioClip gameOverClip;
    public AudioClip deliverClip;
    public AudioClip clearClip;
    public AudioClip swapClip;
    public AudioClip openBoxClip;
    public AudioClip eatClip;
    public AudioClip meowClip;
    public AudioClip punchClip;
    public AudioClip starClip;

    [Tooltip("同時にぶつかっても着地音が重なりすぎない間隔（秒）")]
    public float landInterval = 0.07f;

    /// <summary>鳴らした回数（自動テスト用）</summary>
    public static int ThrowCount, LandCount, MergeCount, GameOverCount, DeliverCount, ClearCount, SwapCount, OpenBoxCount, EatCount, PunchCount;

    private AudioSource main;    // 音程を変えない音
    private AudioSource varied;  // 毎回少し音程を変える音
    private float lastLand = -1f;

    private void Awake()
    {
        instance = this;
        main = CreateSource();
        varied = CreateSource();
        ApplySettings();
    }

    /// <summary>「効果音」ボタンの入り切りを反映する</summary>
    public static void ApplySettings()
    {
        if (instance != null) instance.main.mute = instance.varied.mute = !SoundSettings.EffectsOn;
    }

    private AudioSource CreateSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        return s;
    }

    public static void Throw(float radius)
    {
        if (instance == null) return;
        ThrowCount++;
        instance.PlayVaried(instance.throwClip, radius, 0.7f);
    }

    /// <summary>speed = ぶつかった速さ。弱い接触は鳴らさない</summary>
    public static void Land(float radius, float speed)
    {
        if (instance == null || speed < 1.2f || Time.time - instance.lastLand < instance.landInterval) return;
        instance.lastLand = Time.time;
        LandCount++;
        instance.PlayVaried(instance.landClip, radius, Mathf.Lerp(0.2f, 0.9f, Mathf.InverseLerp(1.2f, 7f, speed)));
    }

    public static void Merge(int resultTier)
    {
        if (instance == null || instance.mergeClips.Length == 0) return;
        MergeCount++;
        instance.main.PlayOneShot(instance.mergeClips[Mathf.Clamp(resultTier - 2, 0, instance.mergeClips.Length - 1)], 0.85f);
    }

    public static void GameOver()
    {
        if (instance == null) return;
        GameOverCount++;
        instance.main.PlayOneShot(instance.gameOverClip, 0.9f);
        Music.Duck(instance.gameOverClip.length);
    }

    public static void Deliver()
    {
        if (instance == null) return;
        DeliverCount++;
        instance.main.PlayOneShot(instance.deliverClip, 0.8f);
    }

    public static void Swap()
    {
        if (instance == null) return;
        SwapCount++;
        instance.main.PlayOneShot(instance.swapClip, 0.8f);
    }

    public static void OpenBox()
    {
        if (instance == null) return;
        OpenBoxCount++;
        instance.main.PlayOneShot(instance.openBoxClip, 0.85f);
    }

    /// <summary>猫がもぐもぐ食べる</summary>
    public static void Eat()
    {
        if (instance == null) return;
        EatCount++;
        instance.main.PlayOneShot(instance.eatClip, 0.7f);
    }

    /// <summary>猫のひと声。毎回少し高さを変える</summary>
    public static void Meow()
    {
        if (instance == null) return;
        instance.varied.pitch = Random.Range(0.95f, 1.08f);
        instance.varied.PlayOneShot(instance.meowClip, 0.6f);
    }

    /// <summary>ねこパンチ</summary>
    public static void Punch()
    {
        if (instance == null) return;
        PunchCount++;
        instance.main.PlayOneShot(instance.punchClip, 0.9f);
    }

    /// <summary>星がメーターに入る</summary>
    public static void Star()
    {
        if (instance != null) instance.main.PlayOneShot(instance.starClip, 0.7f);
    }

    public static void Clear()
    {
        if (instance == null) return;
        ClearCount++;
        instance.main.PlayOneShot(instance.clearClip, 0.9f);
        Music.Duck(instance.clearClip.length);
    }

    // 大きいお菓子ほど低い音にし、毎回わずかに揺らして機械的に聞こえないようにする
    private void PlayVaried(AudioClip clip, float radius, float volume)
    {
        varied.pitch = Mathf.Lerp(1.15f, 0.72f, Mathf.InverseLerp(0.3f, 1.9f, radius)) * Random.Range(0.96f, 1.04f);
        varied.PlayOneShot(clip, volume);
    }
}
