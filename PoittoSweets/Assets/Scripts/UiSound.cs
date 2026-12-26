using UnityEngine;

/// <summary>
/// ボタンを押したときの音。START などはシーンを読み直すので、途中で切れないよう、シーンをまたいで残る。
/// どのボタンがどの音かは Phase1SceneSetup の ButtonSound で決める。
/// </summary>
public class UiSound : MonoBehaviour
{
    public enum Kind
    {
        None, // 押した結果のほうで音が鳴るもの
        Tap,  // ふつう「ぽちっ」
        Go,   // 始まる・進む「ぽろんっ」
        Back, // 閉じる・戻る「ぽこっ」
        Nope, // いまは使えない「ぽすぽす」
    }

    private static UiSound instance;

    [Tooltip("Tap / Go / Back / Nope の順")]
    public AudioClip[] clips;

    /// <summary>鳴らした回数と、いま鳴っているか（自動テスト用）</summary>
    public static int Count;
    public static bool Sounding => instance != null && instance.source.isPlaying;

    private AudioSource source;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.priority = 10;
    }

    public static void Play(Kind kind)
    {
        if (instance == null || kind == Kind.None || !SoundSettings.EffectsOn) return;
        Count++;
        instance.source.PlayOneShot(instance.clips[(int)kind - 1], 0.8f);
    }
}
