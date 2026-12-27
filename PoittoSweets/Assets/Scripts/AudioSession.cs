#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// iPhone の消音（マナーモード）中でも、音量を上げれば音が出るようにする。
/// Unity の既定は「消音に従う」。起動時と、電話などから戻ったときに Unity が既定へ戻すことがあるので、そのつど設定し直す。
/// </summary>
public class AudioSession : MonoBehaviour
{
    [DllImport("__Internal")] private static extern bool PoittoPlayInSilentMode();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() => DontDestroyOnLoad(new GameObject("AudioSession").AddComponent<AudioSession>());

    private void Awake()
    {
        PoittoPlayInSilentMode();
        AudioSettings.OnAudioConfigurationChanged += _ => PoittoPlayInSilentMode(); // イヤホンの抜き差しなど
    }

    /// <summary>広告が音の出しかたを変えたあとに、もどす</summary>
    public static void Restore() => PoittoPlayInSilentMode();

    private void OnApplicationFocus(bool focused)
    {
        if (focused) PoittoPlayInSilentMode();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) PoittoPlayInSilentMode();
    }
}
#endif
