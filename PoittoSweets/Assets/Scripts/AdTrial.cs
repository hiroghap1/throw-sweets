#if POITTO_ADTRIAL
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 広告の確認用アプリ（ビルドに -adtrial を付けたときだけ入る）。その日の無料分を使い切ったことにして、ステージ 12 を 1 投で失敗し、
/// 「広告を見て つづける」を自分で押す。広告を閉じるのは人（または adb）。経過はログに [AdTrial] で出る。
/// </summary>
public class AdTrial : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => DontDestroyOnLoad(new GameObject("AdTrial").AddComponent<AdTrial>());

    private IEnumerator Start()
    {
        AudioListener.volume = 0f; // 確認のときは音を出さない（広告の音は Ads.Show が消す）
        Progress.Save("howto_done", 1);
        Progress.Save("encore_day", DailyMenu.Today);
        Progress.Save("encore_used", Encore.PerDay);
        yield return new WaitForSecondsRealtime(3f);
        Stages.All[11].throws = 1;
        while (true)
        {
            Debug.Log($"[AdTrial] はじめ {Music.State}");
            StageFlow.Current = 12;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield return new WaitForSecondsRealtime(3f);
            var encore = StageFlow.Instance.encore;
            var input = FindFirstObjectByType<InputHandler>();
            float from = Time.realtimeSinceStartup;
            while (!Ads.Ready && Time.realtimeSinceStartup - from < 60f) yield return null;
            Debug.Log($"[AdTrial] 広告の用意={Ads.Ready} かかった秒数={Time.realtimeSinceStartup - from:0.0}");
            while (input.spawner.Current == null) yield return null;
            input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
            while (!encore.panel.activeSelf && !StageFlow.Instance.resultPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(3f);
            Debug.Log($"[AdTrial] 聞かれている={encore.panel.activeSelf} 広告のボタン={encore.adButton.activeSelf} {Music.State}");
            while (encore.panel.activeSelf)
            {
                if (Ads.Ready && encore.adFade.interactable)
                {
                    encore.Watch();
                    while (Ads.Showing) yield return null;
                    yield return new WaitForSecondsRealtime(4f);
                    Debug.Log($"[AdTrial] 広告のあと: パネル={encore.panel.activeSelf} 残り={StageFlow.Instance.ThrowsLeft} 「{encore.ask.text.Replace("\n", " ")}」 時間={Time.timeScale} {Music.State}");
                }
                yield return new WaitForSecondsRealtime(3f);
            }
            yield return new WaitForSecondsRealtime(20f);
        }
    }
}
#endif
