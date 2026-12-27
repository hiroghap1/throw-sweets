#if POITTO_AUTOPLAY
using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

/// <summary>
/// 実機の耐久テスト用。人の代わりに投げ続け、落ちないか・メモリが増え続けないかを記録する。
/// IosBuild に -autoplay を付けて書き出したときだけ入る（ふだんのアプリには含まれない）。
/// </summary>
public class AutoPlay : MonoBehaviour
{
    private int thrown, games, maxSweets;
    private float worstFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.lowMemory += () => Debug.Log("[AutoPlay] メモリ警告");
        StageFlow.Current = StageFlow.Endless;
        DontDestroyOnLoad(new GameObject("__AutoPlay").AddComponent<AutoPlay>());
    }

    private void Start()
    {
        StartCoroutine(Play());
        StartCoroutine(Report());
    }

    private void Update()
    {
        worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
        maxSweets = Mathf.Max(maxSweets, SweetController.All.Count);
        if (!PauseMenu.IsPaused) Time.timeScale = 2f; // 短い時間で多く投げる
    }

    private IEnumerator Play()
    {
        while (true)
        {
            yield return null;
            var gm = GameManager.Instance;
            if (gm == null) continue;
            if (gm.IsGameOver)
            {
                games++;
                int turn = games % (Stages.All.Length + 2); // エンドレス、各ステージ、日替わりを順に
                DailyMenu.Forced = Random.Range(0, DailyMenu.All.Length);
                DailyMenu.Begin();
                yield return new WaitForSecondsRealtime(1f);
                StageFlow.Current = turn > Stages.All.Length ? StageFlow.Daily : turn; // 結果の画面が読んでいる途中で変えない
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                yield return new WaitForSecondsRealtime(0.5f);
                continue;
            }
            var input = FindFirstObjectByType<InputHandler>();
            var encore = StageFlow.Instance.encore;
            if (encore.panel.activeSelf) // 続けるのと、終わるのを混ぜる
            {
                yield return new WaitForSecondsRealtime(0.6f);
                bool more = Random.value < 0.6f;
                Debug.Log($"[AutoPlay] もうちょっと: ステージ={StageFlow.Current} {encore.title.text} 続ける={more} きょうの残り={Encore.Left}");
                if (more) encore.Accept();
                else encore.Decline();
                continue;
            }
            if (input == null || input.spawner.Current == null || encore.Busy) continue;

            float a0 = input.Aim, l0 = input.Lift, a1 = Random.Range(-1f, 1f), l1 = Random.value;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 5f)
            {
                input.SetAim(Mathf.Lerp(a0, a1, t), Mathf.Lerp(l0, l1, t));
                yield return null;
            }
            if (input == null || input.spawner.Current == null || encore.Busy) continue;
            if (thrown % 7 == 3) input.spawner.Swap();
            input.PlaceLauncher();
            input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
            thrown++;

            if (thrown % 40 == 0) // ポーズとリトライも混ぜる
            {
                var menu = FindFirstObjectByType<PauseMenu>();
                menu.Pause();
                yield return new WaitForSecondsRealtime(0.5f);
                if (thrown % 200 == 0) menu.Retry(); else menu.Resume();
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }
    }

    private IEnumerator Report()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(15f);
            var gm = GameManager.Instance;
            Debug.Log($"[AutoPlay] {Time.realtimeSinceStartup:0}秒 投げ={thrown} 合成={SoundPlayer.MergeCount} 終了={games} 個数={SweetController.All.Count}(最大{maxSweets}) " +
                      $"スコア={(gm != null ? gm.scoreText.text : "-")} メモリ={Profiler.GetTotalAllocatedMemoryLong() / 1048576f:0.0}MB 確保={Profiler.GetTotalReservedMemoryLong() / 1048576f:0.0}MB " +
                      $"C#={Profiler.GetMonoUsedSizeLong() / 1048576f:0.0}MB 物={Resources.FindObjectsOfTypeAll<Object>().Length} 最長コマ={worstFrame * 1000f:0}ms");
            worstFrame = 0f;
        }
    }
}
#endif
