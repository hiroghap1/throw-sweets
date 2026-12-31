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
    public AudioClip honeyClip;
    public AudioClip spinClip;
    public AudioClip stampClip;
    [Tooltip("タイムアタック: 残り 10 秒の時計の音と、時間が来たときのベル")]
    public AudioClip tickClip, timeUpClip;
    [Tooltip("バレンタイン: ハートのチョコがたまる / 箱に 1 粒入る")]
    public AudioClip chocoClip, chocoInClip;
    [Tooltip("のどを鳴らす音。つなぎ目なくくり返す")]
    public AudioClip purrClip;
    [Tooltip("お話の音。StorySound の順")]
    public AudioClip[] storyClips;
    [Tooltip("お話の雨の夜。つなぎ目なくくり返す")]
    public AudioClip rainClip;

    public enum StorySound { Page, Suzu, Ding, Wind, Growl, Shooting }
    private static readonly float[] StoryVolumes = { 0.7f, 0.8f, 0.8f, 0.8f, 0.9f, 0.8f };

    [Tooltip("同時にぶつかっても着地音が重なりすぎない間隔（秒）")]
    public float landInterval = 0.07f;

    /// <summary>鳴らした回数（自動テスト用）</summary>
    public static int ThrowCount, LandCount, BumpCount, MergeCount, GameOverCount, DeliverCount, ClearCount, SwapCount, OpenBoxCount, EatCount, PunchCount, JellyCount, SqueakCount, TickCount, TimeUpCount;

    private AudioSource main;    // 音程を変えない音
    private AudioSource varied;  // 毎回少し音程を変える音
    private AudioSource purr, rain; // なでている間・雨の場面の間だけ鳴らし続ける
    private float purrUntil = -1f, rainUntil = -1f;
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
        purr = CreateLoop(purrClip);
        rain = CreateLoop(rainClip);
        ApplySettings();
    }

    /// <summary>猫がのどを鳴らしている間、呼び続ける</summary>
    public static void Purr()
    {
        if (instance != null) instance.purrUntil = Time.time + 0.25f;
    }
    public static bool Purring => instance != null && instance.purr.isPlaying;

    /// <summary>お話の雨の場面の間、呼び続ける</summary>
    public static void Rain()
    {
        if (instance != null) instance.rainUntil = Time.time + 0.25f;
    }
    public static bool Raining => instance != null && instance.rain.isPlaying;

    /// <summary>鳴らしたお話の音（自動テスト用）</summary>
    public static int StoryCount;

    public static void Story(StorySound sound)
    {
        if (instance == null) return;
        StoryCount++;
        instance.main.PlayOneShot(instance.storyClips[(int)sound], StoryVolumes[(int)sound]);
    }

    private void Update()
    {
        Loop(purr, Time.time < purrUntil, 0.85f, 4f);
        Loop(rain, Time.time < rainUntil, 0.55f, 1.2f);
    }

    private static void Loop(AudioSource source, bool on, float volume, float rise)
    {
        if (!on && !source.isPlaying) return;
        if (on && !source.isPlaying) source.Play();
        source.volume = Mathf.MoveTowards(source.volume, on ? volume : 0f, Time.deltaTime * (on ? rise : 2f));
        if (!on && source.volume <= 0f) source.Stop();
    }

    private AudioSource CreateLoop(AudioClip clip)
    {
        AudioSource s = CreateSource();
        s.clip = clip;
        s.loop = true;
        s.volume = 0f;
        return s;
    }

    /// <summary>「効果音」ボタンの入り切りを反映する</summary>
    public static void ApplySettings()
    {
        if (instance == null) return;
        bool mute = !SoundSettings.EffectsOn;
        instance.main.mute = instance.varied.mute = instance.purr.mute = instance.rain.mute = mute;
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

    /// <summary>猫のひと声。毎回少し高さを変える。pitch = 猫ごとの声の高さ（お話）</summary>
    public static void Meow() => Meow(0f);

    public static void Meow(float pitch)
    {
        if (instance == null) return;
        instance.varied.pitch = pitch > 0f ? pitch * Random.Range(0.98f, 1.02f) : Random.Range(0.95f, 1.08f);
        instance.varied.PlayOneShot(instance.meowClip, 0.6f);
    }

    /// <summary>猫パンチ</summary>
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

    /// <summary>はちみつに止まった</summary>
    public static void Honey()
    {
        if (instance == null) return;
        Haptics.Impact(0.35f);
        instance.varied.pitch = Random.Range(0.96f, 1.05f);
        instance.varied.PlayOneShot(instance.honeyClip, 0.75f);
    }

    /// <summary>くるくるお皿に乗った</summary>
    public static void Spin()
    {
        if (instance == null) return;
        Haptics.Impact(0.3f);
        instance.varied.pitch = Random.Range(0.97f, 1.05f);
        instance.varied.PlayOneShot(instance.spinClip, 0.7f);
    }

    /// <summary>肉球のスタンプを押した</summary>
    public static void Stamp()
    {
        if (instance == null) return;
        Haptics.Impact(0.6f);
        instance.main.PlayOneShot(instance.stampClip, 0.9f);
    }

    /// <summary>ハートのチョコがたまった。続けて入るたびに、ド・ミ・ソ・ド と上がる</summary>
    public static void Choco(int order)
    {
        if (instance == null) return;
        Haptics.Impact(0.2f);
        AudioSource source = instance.bumps[instance.bumpTurn++ % instance.bumps.Length];
        source.pitch = Mathf.Pow(2f, new[] { 0, 4, 7, 12 }[order % 4] / 12f);
        source.PlayOneShot(instance.chocoClip, 0.6f);
    }

    /// <summary>箱の紙カップに、1 粒入った。place = 段の中で何番めか。右へ行くほど高い</summary>
    public static void ChocoIn(int place)
    {
        if (instance == null) return;
        Haptics.Impact(0.5f);
        AudioSource source = instance.bumps[instance.bumpTurn++ % instance.bumps.Length];
        source.pitch = Mathf.Pow(2f, new[] { 0, 4, 7 }[place % 3] / 12f);
        source.PlayOneShot(instance.chocoInClip, 0.85f);
    }

    /// <summary>残り 10 秒の、時計の音。step = 何回めか。終わりに近づくほど高くなる</summary>
    public static void Tick(int step)
    {
        if (instance == null) return;
        TickCount++;
        Haptics.Impact(0.25f + 0.05f * step);
        AudioSource source = instance.bumps[instance.bumpTurn++ % instance.bumps.Length];
        source.pitch = Mathf.Pow(2f, (step < 5 ? 0 : step < 7 ? 2 : new[] { 4, 5, 7 }[Mathf.Min(step - 7, 2)]) / 12f);
        source.PlayOneShot(instance.tickClip, 0.9f);
    }

    public static void TimeUp()
    {
        if (instance == null) return;
        TimeUpCount++;
        Haptics.Success();
        instance.main.PlayOneShot(instance.timeUpClip, 0.9f);
        Music.Duck(instance.timeUpClip.length);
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
