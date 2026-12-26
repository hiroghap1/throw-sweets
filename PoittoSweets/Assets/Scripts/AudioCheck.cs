using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// 音が出ないときの調査用。環境変数 POITTO_AUDIOCHECK=1 を付けて起動したときだけ働き、
/// 効果音を順に鳴らして、実際に出力された大きさを記録する（ふだんの起動では何もしない）。
///   xcrun devicectl device process launch --console --environment-variables '{"POITTO_AUDIOCHECK":"1"}' ...
/// Android は環境変数を渡せないので、起動の引数で指定する。
///   adb shell am start -n com.stellacreate.poittosweets/com.unity3d.player.UnityPlayerGameActivity -e unity -audiocheck
/// </summary>
public class AudioCheck : MonoBehaviour
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern string PoittoAudioSession();
#else
    private static string PoittoAudioSession() => "（iPhone だけの項目）";
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Environment.GetEnvironmentVariable("POITTO_AUDIOCHECK") == "1" || Array.IndexOf(Environment.GetCommandLineArgs(), "-audiocheck") >= 0) new GameObject("__AudioCheck").AddComponent<AudioCheck>();
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(1f);
        Debug.Log($"[AudioCheck] {PoittoAudioSession()} / Unity 音量={AudioListener.volume} 停止={AudioListener.pause} 出力={AudioSettings.outputSampleRate}Hz 受け手={FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length} {Music.State}");
        yield return Measure("BGM", 4f);
        Music.Hold = true; // 効果音だけを測る
        yield return new WaitForSecondsRealtime(1.5f);
        foreach (var (name, play) in new (string, Action)[]
        {
            ("ボタン", () => UiSound.Play(UiSound.Kind.Tap)), ("進む", () => UiSound.Play(UiSound.Kind.Go)), ("×", () => UiSound.Play(UiSound.Kind.Back)), ("使えない", () => UiSound.Play(UiSound.Kind.Nope)),
            ("投げる", () => SoundPlayer.Throw(0.5f)), ("着地", () => SoundPlayer.Land(0.5f, 6f)), ("ぶつかる", () => SoundPlayer.Bump(2, 6f)), ("合成", () => SoundPlayer.Merge(5)),
            ("箱", SoundPlayer.OpenBox), ("食べる", SoundPlayer.Eat), ("鳴き声", SoundPlayer.Meow), ("クリア", SoundPlayer.Clear),
        })
        {
            play();
            yield return Measure(name, 0.6f);
            yield return new WaitForSecondsRealtime(0.8f);
        }
        Music.Hold = false;
        Debug.Log("[AudioCheck] 終わり");
    }

    private static IEnumerator Measure(string name, float seconds)
    {
        float peak = 0f;
        var buffer = new float[1024];
        for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
        {
            AudioListener.GetOutputData(buffer, 0);
            foreach (float v in buffer) peak = Mathf.Max(peak, Mathf.Abs(v));
            yield return null;
        }
        Debug.Log($"[AudioCheck] {name} 出力の大きさ={peak:0.000}");
    }
}
