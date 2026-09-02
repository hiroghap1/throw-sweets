using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ルック開発用の「モック比較ショット」。Game シーンにサンプルのスイーツを並べ、
/// メインカメラを 1080x1920 で PNG に書き出す。シーンは保存しない。
///
/// ヘッドレス実行:
///   Unity -batchmode -projectPath PoittoSweets -executeMethod BeautyShot.Render -shotOut /path/out.png -quit
/// </summary>
public static class BeautyShot
{
    private const string ScenePath = "Assets/Scenes/Game.unity";

    // モック（image.png）の配置を大まかに写した見本配置。(tier, x, z)
    // モデル確認用: 手前に一列（-shotLayout lineup）
    private static readonly (int tier, float x, float z)[] Lineup =
    {
        (1, -1.35f, 0.4f), (2, -0.55f, 0.6f), (3, 0.45f, 0.8f), (4, 1.3f, 1.2f),
        (1, -0.9f, 2.6f), (2, 0.1f, 2.8f), (3, 1.0f, 3.2f),
    };

    private static readonly (int tier, float x, float z)[] Layout =
    {
        (2, -1.15f, 5.2f), (3, -1.35f, 3.9f), (1, -0.35f, 4.4f), (1, 0.55f, 4.2f), (3, 1.25f, 4.9f),
        (2, -0.25f, 2.9f), (4, 1.05f, 3.2f),
        (4, -1.05f, 1.9f), (1, 0.45f, 1.9f), (2, 1.25f, 1.4f),
        (1, 1.15f, 0.2f),
    };

    [MenuItem("PoittoSweets/ルック確認ショットを書き出し")]
    public static void RenderFromMenu()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "beauty.png");
        RenderTo(path);
        EditorUtility.RevealInFinder(path);
    }

    /// <summary>シーンを組み立て直してから書き出す（ヘッドレスのルック反復用）</summary>
    public static void SetupAndRender()
    {
        Phase1SceneSetup.Run();
        Render();
    }

    public static void Render()
    {
        string[] args = Environment.GetCommandLineArgs();
        string path = null;
        string layout = null;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-shotOut") path = args[i + 1];
            if (args[i] == "-shotLayout") layout = args[i + 1];
        }
        if (string.IsNullOrEmpty(path))
            path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "beauty.png");
        RenderTo(path, layout == "lineup" ? Lineup : Layout);
    }

    private static void RenderTo(string path, (int tier, float x, float z)[] layout = null)
    {
        layout ??= Layout;
        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);

        SweetData[] tiers = AssetDatabase.FindAssets("t:SweetData", new[] { "Assets/ScriptableObjects/SweetData" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<SweetData>)
            .Where(d => d != null).OrderBy(d => d.tier).ToArray();

        var root = new GameObject("__BeautyShotSamples");
        try
        {
            foreach (var (tier, x, z) in layout)
            {
                SweetData d = tiers[tier - 1];
                if (d.prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(d.prefab, root.transform);
                go.transform.position = new Vector3(x, SurfaceY(z) + d.radius, z);
            }
            // 発射ライン上の保持スイーツ（マカロン）
            {
                SweetData d = tiers[0];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(d.prefab, root.transform);
                go.transform.position = new Vector3(0f, 0.14f + d.radius, -2.0f);
            }
            Camera cam = Camera.main;
            if (cam == null) throw new Exception("Main Camera が見つかりません");

            // NEXT プレビュー（モックと同じくチョコシュー）
            var preview = UnityEngine.Object.FindFirstObjectByType<NextPreview>();
            if (preview != null) preview.Show(tiers[1]);
            SweetFace.RefreshAll(cam);
            if (preview != null) preview.previewCamera.Render();

            // HUD を一緒に写すため一時的にカメラ描画へ切り替える（保存しないので元に戻す必要はないが念のため）
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
            }

            const int w = 1080, h = 1920;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;

            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Debug.Log($"[BeautyShot] 書き出し完了: {path}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    // カウンター天面の高さ（InputHandler.SurfaceY と同じ式）
    private static float SurfaceY(float z) => 0.14f - (z + 2.0f) * Mathf.Tan(2f * Mathf.Deg2Rad);
}
