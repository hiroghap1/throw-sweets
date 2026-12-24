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
            Debug.Log($"[Playtest] 投げた数={thrown} 残り={SweetController.All.Count} 最大ティア={merges} スコア={GameManager.Instance.scoreText.text} 画面外={offscreen} 落下={fell} 最奥z={maxZ:0.00} ゲームオーバー={GameManager.Instance.IsGameOver}");
            EditorApplication.Exit(0);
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
