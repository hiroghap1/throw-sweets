using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 自動テストプレイ。Play モードで実際に投げ、途中経過の画面と、画面外・壁抜けの有無を記録する。
///   Unity -batchmode -projectPath PoittoSweets -executeMethod Playtest.Run -playtestOut /path/dir （-quit は付けない）
/// </summary>
public static class Playtest
{
    private static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!Application.isBatchMode || Arg("-playtestOut") == null) return;
        new GameObject("__Playtest").AddComponent<Runner>();
    }

    private class Runner : MonoBehaviour
    {
        private IEnumerator Start()
        {
            string dir = Arg("-playtestOut");
            Directory.CreateDirectory(dir);
            UnityEngine.Random.InitState(3);
            Time.captureDeltaTime = 1f / 60f;
            var input = FindFirstObjectByType<InputHandler>();
            var spawner = input.spawner;
            yield return CheckPause(dir);
            yield return CheckEffect(dir);
            int merges = 0, offscreen = 0, fell = 0, thrown = 0;
            float maxZ = -99f;
            for (int i = 0; i < 24 && !GameManager.Instance.IsGameOver; i++)
            {
                while (spawner.Current == null && !GameManager.Instance.IsGameOver) yield return null;
                if (GameManager.Instance.IsGameOver) break;
                Vector3 p = input.transform.position;
                p.x = UnityEngine.Random.Range(-1.3f, 1.3f); // 範囲外の値は InputHandler が壁の内側に戻す
                input.transform.position = p;
                yield return null;
                yield return null;
                if (i is 0 or 6 or 14) yield return Shot(Path.Combine(dir, $"play_{i:00}.png"), 1080, 1920);
                float rad = UnityEngine.Random.Range(25f, 65f) * Mathf.Deg2Rad;
                spawner.Throw(new Vector3(0f, Mathf.Sin(rad), Mathf.Cos(rad)) * input.throwSpeed);
                thrown++;
                for (int f = 0; f < 150; f++)
                {
                    if (i == 6 && f == 25) yield return Shot(Path.Combine(dir, "play_air.png"), 1080, 1920);
                    yield return null;
                }
                foreach (var s in SweetController.All.Where(s => s.Launched))
                {
                    Vector3 pos = s.transform.position;
                    maxZ = Mathf.Max(maxZ, pos.z);
                    if (pos.y < InputHandler.SurfaceY(pos.z) - 0.1f) fell++;
                    Vector3 v = Camera.main.WorldToViewportPoint(pos);
                    if (v.x < 0f || v.x > 1f) offscreen++;
                }
                merges = Mathf.Max(merges, SweetController.All.Count == 0 ? 0 : SweetController.All.Max(s => s.data.tier));
            }
            yield return Shot(Path.Combine(dir, "play_end.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "play_end_iphone.png"), 1179, 2556);
            string summary = $"[Playtest] 投げた数={thrown} 残り={SweetController.All.Count} 最大ティア={merges} スコア={GameManager.Instance.scoreText.text} 画面外={offscreen} 落下={fell} 最奥z={maxZ:0.00} ゲームオーバー={GameManager.Instance.IsGameOver}";
            Debug.Log(summary);

            Debug.Log($"[Playtest] 音 投げ={SoundPlayer.ThrowCount} 着地={SoundPlayer.LandCount} 合成={SoundPlayer.MergeCount}");

            // リトライ: シーンを読み直し、時間が動いた状態で最初から始まること
            DontDestroyOnLoad(gameObject);
            yield return Click("PauseButton");
            yield return Click("RetryButton");
            for (int i = 0; i < 10; i++) yield return null;
            Debug.Log($"[Playtest] リトライ={!PauseMenu.IsPaused && Time.timeScale == 1f && GameManager.Instance.scoreText.text == "0" && SweetController.All.Count == 1}");

            // ゲームオーバー: 発射ラインの上に置いたままにすると終わり、音が 1 回だけ鳴ること
            Vector3 over = new(0.9f, InputHandler.SurfaceY(-1.9f) + 0.3f, -1.9f);
            var stuck = Instantiate(MergeSystem.Instance.tiers[0].prefab, over, Quaternion.identity);
            stuck.GetComponent<Rigidbody>().isKinematic = true;
            stuck.GetComponent<SweetController>().OnLaunched();
            for (int i = 0; i < 420; i++) yield return null;
            yield return Shot(Path.Combine(dir, "gameover.png"), 1080, 1920);
            Debug.Log($"[Playtest] ゲームオーバー={GameManager.Instance.IsGameOver} 音={SoundPlayer.GameOverCount}");
            EditorApplication.Exit(0);
        }

        // ポーズ中は時間が止まり、再開で戻ること。ボタンは本物のクリックと同じ経路で押す
        private static IEnumerator CheckPause(string dir)
        {
            yield return Shot(Path.Combine(dir, "start.png"), 1080, 1920);
            yield return Click("PauseButton");
            yield return null;
            float t0 = Time.time;
            yield return Shot(Path.Combine(dir, "pause.png"), 1080, 1920);
            for (int i = 0; i < 10; i++) yield return null;
            if (!PauseMenu.IsPaused) yield break;
            bool stopped = PauseMenu.IsPaused && Mathf.Approximately(Time.time, t0);
            yield return Click("ResumeButton");
            yield return null;
            yield return null;
            Debug.Log($"[Playtest] ポーズで停止={stopped} 再開={!PauseMenu.IsPaused && Time.time > t0}");
        }

        // 画面を出さない実行では Overlay の Canvas が描かれず当たり判定も作られないので、カメラ描画に切り替えて押す
        private static IEnumerator Click(string name)
        {
            Camera cam = Camera.main;
            var canvas = FindFirstObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            yield return null;
            cam.Render();
            yield return null;
            var events = UnityEngine.EventSystems.EventSystem.current;
            var rt = (RectTransform)GameObject.Find(name).transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var data = new UnityEngine.EventSystems.PointerEventData(events) { position = at };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().Raycast(data, hits);
            string top = hits.Count > 0 ? hits[0].gameObject.name : "なし";
            if (top != name) Debug.LogError($"[Playtest] {name} を押せない（一番手前: {top}）");
            else UnityEngine.EventSystems.ExecuteEvents.Execute(hits[0].gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            Debug.Log($"[Playtest] {name} の上は投げる操作にしない={PauseMenu.IsOverPauseButton(at)}");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        // 同じお菓子を 2 つ重ねて合成させ、キラキラを写す
        private static IEnumerator CheckEffect(string dir)
        {
            var tiers = MergeSystem.Instance.tiers;
            foreach (int tier in new[] { 1, 3, 7 })
            {
                SweetData d = tiers[tier - 1];
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = new Vector3(s * d.radius * 0.8f, InputHandler.SurfaceY(4f) + d.radius, 4f);
                    Instantiate(d.prefab, p, Quaternion.identity).GetComponent<SweetController>().OnLaunched();
                }
                for (int f = 0; f < 14; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"merge_{tier + 1}.png"), 1080, 1920);
                for (int f = 0; f < 80; f++) yield return null;
                Debug.Log($"[Playtest] 合成 {tier}→{tier + 1}: {SweetController.All.Any(s => s.Launched && s.data.tier == tier + 1)}");
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject);
                yield return null;
            }
        }

        private static IEnumerator Shot(string path, int w, int h)
        {
            Camera cam = Camera.main;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var canvas = FindFirstObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            cam.targetTexture = rt;
            yield return null; // 画角・HUD の再計算を待つ
            yield return null;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            // 計測中の画角も 9:16 に固定したいので、描画先は残したまま次の Shot で差し替える
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Destroy(tex);
        }
    }
}
