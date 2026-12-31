using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// BGM。タイトルとステージ選択、遊んでいる間で曲を替える。シーンを読み直しても（リトライや次のステージ）途切れず鳴り続ける。ポーズ中と、クリア・ゲームオーバーの音が鳴る間は小さくする。
/// ほかのアプリで音楽を聴いているときは鳴らさない（ボタンで入れ直せば鳴る）。
/// </summary>
public class Music : MonoBehaviour
{
    private static Music instance;

    [Tooltip("タイトルとステージ選択の曲")]
    public AudioClip menuClip;
    [Tooltip("遊んでいる間の曲")]
    public AudioClip playClip;
    [Range(0f, 1f)] public float volume = 0.35f;

    /// <summary>一時的に止める（AudioCheck 用）</summary>
    public static bool Hold;
    /// <summary>いまの状態（調査とテスト用）</summary>
    public static string State => instance == null ? "BGM なし" : $"BGM 曲={instance.Now.clip.name} 音量={instance.Now.volume:0.00} 再生={instance.Now.isPlaying} 位置={instance.Now.time:0.0}秒 速さ={instance.Now.pitch:0.00} もう一方={instance.Other.volume:0.00} ほかのアプリの音楽={instance.otherApp}";
    public static float Volume => instance == null || !instance.Now.isPlaying ? 0f : instance.Now.volume;
    /// <summary>いま流れている曲の名前（テスト用）。2 曲が重なっている間は "+" でつなぐ</summary>
    public static string Playing => instance == null ? "" : string.Join("+", new[] { instance.menu, instance.play }.Where(s => s.isPlaying && s.volume > 0f).Select(s => s.clip.name));

    private AudioSource menu, play;
    private AudioSource Now => StageFlow.Playing ? play : menu;
    private AudioSource Other => StageFlow.Playing ? menu : play;
    private bool on, otherApp;
    private float duckUntil;

    private void Awake()
    {
        if (instance != null)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        menu = CreateSource(menuClip);
        play = CreateSource(playClip);
        on = SoundSettings.MusicOn;
        otherApp = PoittoOtherMusicPlaying();
    }

    private AudioSource CreateSource(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = true;
        source.clip = clip;
        source.volume = 0f;
        source.priority = 0; // 効果音がたくさん重なっても、曲は消えない
        return source;
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused && instance == this && !Ads.Showing) otherApp = PoittoOtherMusicPlaying(); // 広告から戻ったときは調べない（広告の音を、ほかのアプリの音楽とまちがえる）
    }

    /// <summary>「音楽」ボタンの入り切りを反映する。自分で入れたときは、ほかのアプリの音楽と重なっても鳴らす</summary>
    public static void ApplySettings()
    {
        if (instance == null) return;
        instance.on = SoundSettings.MusicOn;
        instance.otherApp = false;
    }

    /// <summary>短い曲が鳴る間、BGM を下げる</summary>
    public static void Duck(float seconds)
    {
        if (instance != null) instance.duckUntil = Time.unscaledTime + seconds;
    }

    private void Update()
    {
        float target = !on || otherApp || Hold ? 0f : volume;
        if (PauseMenu.IsPaused) target *= 0.45f;
        if (Time.unscaledTime < duckUntil) target *= 0.15f;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); // シーンの読み込みで長くなった 1 コマで、急に切り替わらないように

        // もう一方の曲は消して、頭に戻しておく（次は最初から始まる）
        AudioSource now = Now, other = Other;
        if (other.isPlaying)
        {
            other.volume = Mathf.MoveTowards(other.volume, 0f, dt * 0.7f);
            if (other.volume <= 0f) other.Stop();
        }
        // 前の曲が小さくなってから入る。曲の頭は聞かせたいので、早めに上げる
        if (other.isPlaying && other.volume > volume * 0.35f) target = 0f;
        play.pitch = Mathf.MoveTowards(play.pitch, TimeAttack.Rushing ? 1.16f : 1f, dt * 0.4f); // タイムアタックの残り 10 秒は、曲が速くなる
        now.volume = Mathf.MoveTowards(now.volume, target, dt * (target < now.volume ? 0.9f : now.isPlaying && now.time > 1.5f ? 0.3f : 0.9f));
        if (now.volume <= 0f && now.isPlaying) now.Pause();
        else if (now.volume > 0f && !now.isPlaying) now.Play();
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern bool PoittoOtherMusicPlaying();
#elif UNITY_ANDROID && !UNITY_EDITOR
    // 「音楽が鳴っているか」を聞く標準の方法（isMusicActive）には、自分の音も含まれてしまう。
    // 鳴っている音の一覧から、音楽・話し声・映像と名乗っているものを探す（Unity の音は種類なしなので含まれない）
    private static bool PoittoOtherMusicPlaying()
    {
        using var version = new AndroidJavaClass("android.os.Build$VERSION");
        if (version.GetStatic<int>("SDK_INT") < 26) return false; // 一覧は Android 8 から
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var audio = activity.Call<AndroidJavaObject>("getSystemService", "audio");
        using var list = audio.Call<AndroidJavaObject>("getActivePlaybackConfigurations");
        for (int i = 0, n = list.Call<int>("size"); i < n; i++)
        {
            using var playing = list.Call<AndroidJavaObject>("get", i);
            using var kind = playing.Call<AndroidJavaObject>("getAudioAttributes");
            int usage = kind.Call<int>("getUsage"), content = kind.Call<int>("getContentType");
            if (usage == 1 && content is >= 1 and <= 3) return true; // USAGE_MEDIA の SPEECH / MUSIC / MOVIE
            if (usage == 0) return true;                             // 用途を名乗らない古いアプリ（Unity の音は USAGE_MEDIA で種類なし）
        }
        return false;
    }
#else
    private static bool PoittoOtherMusicPlaying() => false;
#endif
}
