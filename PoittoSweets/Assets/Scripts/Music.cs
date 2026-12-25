using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// BGM。シーンを読み直しても（リトライ）途切れず鳴り続ける。ポーズ中と、クリア・ゲームオーバーの音が鳴る間は小さくする。
/// ほかのアプリで音楽を聴いているときは鳴らさない（ボタンで入れ直せば鳴る）。
/// </summary>
public class Music : MonoBehaviour
{
    private static Music instance;

    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.35f;

    /// <summary>一時的に止める（AudioCheck 用）</summary>
    public static bool Hold;
    /// <summary>いまの状態（調査とテスト用）</summary>
    public static string State => instance == null ? "BGM なし" : $"BGM 音量={instance.source.volume:0.00} 再生={instance.source.isPlaying} 位置={instance.source.time:0.0}秒 ほかのアプリの音楽={instance.otherApp}";
    public static float Volume => instance == null || !instance.source.isPlaying ? 0f : instance.source.volume;

    private AudioSource source;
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
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = true;
        source.clip = clip;
        source.volume = 0f;
        source.priority = 0; // 効果音がたくさん重なっても、曲は消えない
        on = SoundSettings.MusicOn;
        otherApp = PoittoOtherMusicPlaying();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused && instance == this) otherApp = PoittoOtherMusicPlaying();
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
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * (target < source.volume ? 0.9f : 0.3f));

        if (source.volume <= 0f && source.isPlaying) source.Pause();
        else if (source.volume > 0f && !source.isPlaying) source.Play();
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
