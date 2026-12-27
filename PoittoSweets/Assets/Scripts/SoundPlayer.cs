using UnityEngine;

/// <summary>効果音の再生窓口。手に伝わる振動（Haptics）も、同じきっかけでここから出す。シーンに無くても（テストなど）呼び出し側はそのまま動く。</summary>
public class SoundPlayer : MonoBehaviour
{
    private static SoundPlayer instance;

    public AudioClip throwClip;
    public AudioClip landClip;
    [Tooltip("お菓子どうしがぶつかる音。「ぽんっ」「ぽよん」「ぽこっ」。高さはド（C5）")]
    public AudioClip[] bumpClips;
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
    public AudioClip jellyClip;
    public AudioClip jellyGoneClip;
    public AudioClip squeakClip;
    public AudioClip stampClip;
    [Tooltip("のどを鳴らす音。つなぎ目なくくり返す")]
    public AudioClip purrClip;

    [Tooltip("同時にぶつかっても着地音が重なりすぎない間隔（秒）")]
    public float landInterval = 0.07f;

    /// <summary>鳴らした回数（自動テスト用）</summary>
    public static int ThrowCount, LandCount, BumpCount, MergeCount, GameOverCount, DeliverCount, ClearCount, SwapCount, OpenBoxCount, EatCount, PunchCount, JellyCount, SqueakCount;

    private AudioSource main;    // 音程を変えない音
    private AudioSource varied;  // 毎回少し音程を変える音
    private AudioSource purr;    // なでている間だけ鳴らし続ける
    private float purrUntil = -1f;
    private float lastLand = -1f;

    // お菓子の大きさ（ティア 1〜11）ごとの高さ。小さいほど高い。BGM（ハ長調）と重なっても濁らない ド・レ・ミ・ソ・ラ だけを使う
    private static readonly int[] BumpNotes = { 84, 81, 79, 76, 74, 72, 69, 67, 64, 62, 60 };
    private const int BumpBase = 72; // 元の音の高さ
    private readonly AudioSource[] bumps = new AudioSource[4]; // 音程を変えると鳴っている途中の音まで変わるので、順番に使い回す
    private int bumpTurn, lastBump = -1;

    private void Awake()
    {
        instance = this;
        main = CreateSource();
        varied = CreateSource();
        for (int i = 0; i < bumps.Length; i++) bumps[i] = CreateSource();
        purr = CreateSource();
        purr.clip = purrClip;
        purr.loop = true;
        purr.volume = 0f;
        ApplySettings();
    }

    /// <summary>猫がのどを鳴らしている間、呼び続ける</summary>
    public static void Purr()
    {
        if (instance != null) instance.purrUntil = Time.time + 0.25f;
    }
    public static bool Purring => instance != null && instance.purr.isPlaying;

    private void Update()
    {
        bool on = Time.time < purrUntil;
        if (!on && !purr.isPlaying) return;
        if (on && !purr.isPlaying) purr.Play();
        purr.volume = Mathf.MoveTowards(purr.volume, on ? 0.85f : 0f, Time.deltaTime * (on ? 4f : 2f));
        if (!on && purr.volume <= 0f) purr.Stop();
    }

    /// <summary>「効果音」ボタンの入り切りを反映する</summary>
    public static void ApplySettings()
    {
        if (instance == null) return;
        bool mute = !SoundSettings.EffectsOn;
        instance.main.mute = instance.varied.mute = instance.purr.mute = mute;
        foreach (AudioSource s in instance.bumps) s.mute = mute;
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

    /// <summary>お菓子どうし（または箱）がぶつかった。tier = 投げたお菓子の大きさ、speed = ぶつかった速さ。弱い接触は鳴らさない</summary>
    public static void Bump(int tier, float speed)
    {
        if (instance == null || instance.bumpClips.Length == 0 || speed < 0.9f || Time.time - instance.lastLand < instance.landInterval) return;
        instance.lastLand = Time.time;
        BumpCount++;
        // 同じ鳴き方が続かないように選ぶ
        int pick = Random.Range(0, instance.bumpClips.Length);
        if (pick == instance.lastBump) pick = (pick + 1) % instance.bumpClips.Length;
        instance.lastBump = pick;
        AudioSource source = instance.bumps[instance.bumpTurn++ % instance.bumps.Length];
        source.pitch = Mathf.Pow(2f, (BumpNotes[Mathf.Clamp(tier, 1, BumpNotes.Length) - 1] - BumpBase) / 12f);
        source.PlayOneShot(instance.bumpClips[pick], Mathf.Lerp(0.25f, 0.85f, Mathf.InverseLerp(0.9f, 6f, speed)));
    }

    /// <summary>カウンターなどに落ちた。speed = ぶつかった速さ。弱い接触は鳴らさない</summary>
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
        Haptics.Impact(Mathf.Lerp(0.25f, 1f, (resultTier - 2) / 8f));
        instance.main.PlayOneShot(instance.mergeClips[Mathf.Clamp(resultTier - 2, 0, instance.mergeClips.Length - 1)], 0.85f);
    }

    public static void GameOver()
    {
        if (instance == null) return;
        GameOverCount++;
        Haptics.Fail();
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
        Haptics.Impact(0.6f);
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
        Haptics.Impact(0.7f);
        instance.main.PlayOneShot(instance.punchClip, 0.9f);
    }

    /// <summary>プリンにぶつかった。left = あと何回で消えるか。小さくなるほど高い音（ド → ミ）になり、0 なら消える</summary>
    public static void Jelly(int left)
    {
        if (instance == null) return;
        JellyCount++;
        if (left == 0)
        {
            instance.main.PlayOneShot(instance.jellyGoneClip, 0.85f);
            return;
        }
        AudioSource source = instance.bumps[instance.bumpTurn++ % instance.bumps.Length];
        source.pitch = left == 1 ? Mathf.Pow(2f, 4f / 12f) : 1f;
        source.PlayOneShot(instance.jellyClip, 0.85f);
    }

    /// <summary>ねずみにぶつかった</summary>
    public static void Squeak()
    {
        if (instance == null) return;
        SqueakCount++;
        instance.varied.pitch = Random.Range(0.96f, 1.06f);
        instance.varied.PlayOneShot(instance.squeakClip, 0.7f);
    }

    /// <summary>肉球のスタンプを押した</summary>
    public static void Stamp()
    {
        if (instance == null) return;
        Haptics.Impact(0.6f);
        instance.main.PlayOneShot(instance.stampClip, 0.9f);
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
        Haptics.Success();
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
