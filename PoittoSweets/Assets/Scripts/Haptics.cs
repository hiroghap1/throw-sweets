using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// 手に伝わる振動。効果音と同じきっかけで SoundPlayer から呼ばれ、大きいお菓子ほど強くなる。
/// ポーズ画面のボタンで切れる。端末の設定で振動を切っている人には、端末側が鳴らさない。
/// </summary>
public static class Haptics
{
    /// <summary>震えた回数と、最後の強さ（自動テスト用。成功 = 2、おしまい = 3）</summary>
    public static int Count;
    public static float Last;

    private const float Gap = 0.06f; // 続けて起きても、びりびりとつながらない間隔（秒）
    private static float lastTime = -1f;

    /// <summary>コツッと 1 回。strength = 0（かすか）〜 1（どすん）</summary>
    public static void Impact(float strength)
    {
        strength = Mathf.Clamp01(strength);
        bool soon = Time.unscaledTime - lastTime < Gap;
        if (!SoundSettings.VibrationOn || (soon && strength <= Last)) return; // 直後でも、もっと強いものは通す
        Mark(strength);
        int kind = strength < 0.4f ? 0 : strength < 0.75f ? 1 : 2;
        Play(kind, Mathf.Lerp(0.55f, 1f, strength));
    }

    /// <summary>クリアなどの「トトン」</summary>
    public static void Success()
    {
        if (!SoundSettings.VibrationOn) return;
        Mark(2f);
        Play(3, 1f);
    }

    /// <summary>ゲームオーバー</summary>
    public static void Fail()
    {
        if (!SoundSettings.VibrationOn) return;
        Mark(3f);
        Play(4, 1f);
    }

    private static void Mark(float strength)
    {
        Count++;
        Last = strength;
        lastTime = Time.unscaledTime;
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void PoittoHaptic(int kind, float strength);
    private static void Play(int kind, float strength) => PoittoHaptic(kind, strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
    private static int sdk;
    private static bool broken;
    private static AndroidJavaObject vibrator;
    private static readonly AndroidJavaObject[] effects = new AndroidJavaObject[5];

    private static void Play(int kind, float strength)
    {
        if (broken) return;
        try
        {
            if (sdk == 0) Prepare();
            if (sdk < 26) Handheld.Vibrate(); // 古い端末。この呼び出しがあると、振動の許可（VIBRATE）を Unity が自動で書き足す
            else vibrator.Call("vibrate", effects[kind]);
        }
        catch (Exception e) // 振動が使えない端末でも、遊びは止めない
        {
            broken = true;
            Debug.LogWarning($"[Haptics] 振動を使えません: {e.Message}");
        }
    }

    private static void Prepare()
    {
        using var version = new AndroidJavaClass("android.os.Build$VERSION");
        sdk = version.GetStatic<int>("SDK_INT");
        if (sdk < 26) return;
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
        using var maker = new AndroidJavaClass("android.os.VibrationEffect");
        int[] presets = { 2, 0, 5 }; // EFFECT_TICK / EFFECT_CLICK / EFFECT_HEAVY_CLICK
        long[] lengths = { 12, 22, 40 };
        for (int i = 0; i < 3; i++)
            effects[i] = sdk >= 29 ? maker.CallStatic<AndroidJavaObject>("createPredefined", presets[i]) : maker.CallStatic<AndroidJavaObject>("createOneShot", lengths[i], -1);
        effects[3] = maker.CallStatic<AndroidJavaObject>("createWaveform", new long[] { 0, 25, 80, 45 }, -1);
        effects[4] = maker.CallStatic<AndroidJavaObject>("createWaveform", new long[] { 0, 70 }, -1);
    }
#else
    private static void Play(int kind, float strength) { }
#endif
}
