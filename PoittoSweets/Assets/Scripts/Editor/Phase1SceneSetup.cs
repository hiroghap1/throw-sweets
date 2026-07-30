using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Phase1SceneSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";

    // Phase 1 プレースホルダー用のティア色（パステル寄り）
    private static readonly Color[] TierColors =
    {
        new(0.97f, 0.62f, 0.75f), // T1 マカロン: ピンク
        new(0.55f, 0.35f, 0.24f), // T2 チョコシュー: 茶
        new(0.96f, 0.82f, 0.53f), // T3 カップケーキ: クリーム
        new(0.79f, 0.89f, 0.65f), // T4 ロールケーキ: 抹茶
        new(1.00f, 0.95f, 0.88f), // T5 ショートケーキ: 白
        new(0.76f, 0.61f, 0.83f), // T6 デコレーション: 紫
        new(0.95f, 0.58f, 0.54f), // T7 ホールケーキ: サーモン
        new(0.91f, 0.30f, 0.24f), // T8 グランドいちご: 赤
    };

    [MenuItem("PoittoSweets/Phase 1 シーンセットアップ")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Phase1] Play 中は実行できません。■ ボタンで Play を停止してから実行してください");
            return;
        }
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        SweetData[] tiers = LoadTiers();
        if (tiers.Length != 8)
        {
            Debug.LogError($"[Phase1] SweetData が 8 件見つかりません（{tiers.Length} 件）。先に「プロジェクト初期セットアップ」を実行してください");
            return;
        }

        // TMP Essential Resources 未インポート時は TMP_Settings へのアクセス自体が NRE を投げる
        bool tmpReady;
        try { tmpReady = TMP_Settings.defaultFontAsset != null; }
        catch { tmpReady = false; }
        if (!tmpReady)
        {
            Debug.LogError("[Phase1] TMP Essential Resources が未インポートです。ダイアログの「Import TMP Essentials」（または Window → TextMeshPro → Import TMP Essential Resources）を実行してから、もう一度このメニューを実行してください");
            return;
        }

        CreateSweetPrefabs(tiers);

        // 再実行できるよう、生成済みオブジェクトは一度削除する
        foreach (string name in new[] { "Stage", "Launcher", "GameManager", "HUD" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        BuildStage();
        SetupCamera();
        SetupLight();
        SweetSpawner spawner = BuildLauncher(tiers);
        BuildGameManagerAndHud(tiers);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[Phase1] シーンセットアップ完了。Game ビューを縦長（1080x1920）にして Play で確認してください");
    }

    private static SweetData[] LoadTiers()
    {
        return AssetDatabase.FindAssets("t:SweetData", new[] { "Assets/ScriptableObjects/SweetData" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<SweetData>)
            .Where(d => d != null)
            .OrderBy(d => d.tier)
            .ToArray();
    }

    private static void CreateSweetPrefabs(SweetData[] tiers)
    {
        PhysicsMaterial physMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/Materials/SweetPhysics.physicMaterial");
        if (physMat == null)
        {
            physMat = new PhysicsMaterial("SweetPhysics");
            AssetDatabase.CreateAsset(physMat, "Assets/Materials/SweetPhysics.physicMaterial");
        }
        physMat.bounciness = 0.3f;
        physMat.dynamicFriction = 0.3f; // 大理石の上をすべる感触
        physMat.staticFriction = 0.3f;
        physMat.bounceCombine = PhysicsMaterialCombine.Average;
        EditorUtility.SetDirty(physMat);

        if (!AssetDatabase.IsValidFolder("Assets/Materials/Sweets"))
            AssetDatabase.CreateFolder("Assets/Materials", "Sweets");

        // 顔アトラス（アルファ切り抜きの Unlit）。全ティア共通
        var faceTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/FaceAtlas.png");
        Material faceMat = GetOrCreateMaterial("Assets/Materials/FaceAtlas.mat", "Universal Render Pipeline/Unlit", Color.white);
        faceMat.mainTexture = faceTex;
        faceMat.SetFloat("_AlphaClip", 1f);
        faceMat.EnableKeyword("_ALPHATEST_ON");
        faceMat.SetFloat("_Cutoff", 0.5f);
        if (faceTex == null)
            Debug.LogWarning("[Phase1] Assets/Textures/FaceAtlas.png が見つかりません。顔が表示されません");

        for (int i = 0; i < tiers.Length; i++)
        {
            SweetData data = tiers[i];
            Material mat = GetOrCreateMaterial($"Assets/Materials/Sweets/{data.name}.mat", "Universal Render Pipeline/Lit", TierColors[i]);

            // Blender モデル（直径 1m・原点中心）があればそれを使い、なければ色分け球
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Sweets/{data.name}.fbx");
            GameObject temp;
            SphereCollider col;
            if (model != null)
            {
                temp = new GameObject(data.name);
                GameObject visual = Object.Instantiate(model, temp.transform);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                // カメラ（俯角 34°）から「ほぼ真横」に見えるよう奥へ傾ける。
                // 物理は球コライダー + 回転フリーズなので見た目だけの調整
                visual.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                RemapModelMaterials(visual);
                col = temp.AddComponent<SphereCollider>();
            }
            else
            {
                temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                temp.name = data.name;
                temp.GetComponent<Renderer>().sharedMaterial = mat;
                col = temp.GetComponent<SphereCollider>();
            }
            temp.transform.localScale = Vector3.one * (data.radius * 2f);
            col.sharedMaterial = physMat;

            var rb = temp.AddComponent<Rigidbody>();
            rb.mass = data.mass;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.freezeRotation = true; // モデルは転がさない。移動は大理石上の「すべり」で表現
            rb.maxDepenetrationVelocity = 2f; // 合成時のめり込み解消で周囲が吹き飛ばないよう制限

            temp.AddComponent<SweetController>().data = data;

            var faceGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            faceGo.name = "Face";
            Object.DestroyImmediate(faceGo.GetComponent<MeshCollider>());
            faceGo.transform.SetParent(temp.transform, false);
            faceGo.transform.localPosition = new Vector3(0, 0, -0.52f);
            faceGo.transform.localScale = Vector3.one * 0.55f;
            var faceRend = faceGo.GetComponent<MeshRenderer>();
            faceRend.sharedMaterial = faceMat;
            faceRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            faceRend.receiveShadows = false;
            faceGo.AddComponent<SweetFace>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"Assets/Prefabs/Sweets/{data.name}.prefab");
            Object.DestroyImmediate(temp);

            data.prefab = prefab;
            EditorUtility.SetDirty(data);
        }
    }

    // FBX 埋め込みマテリアルを、つや設定済みの URP マテリアルアセットに置き換える
    // （色は FBX 側の値を毎回同期するので、生成スクリプトの色変更がそのまま反映される）
    private static void RemapModelMaterials(GameObject visual)
    {
        foreach (var r in visual.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string matName = mats[i].name;
                string path = $"Assets/Materials/Sweets/Model_{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(m, path);
                }
                m.color = mats[i].color;
                if (mats[i].mainTexture != null)
                    m.mainTexture = mats[i].mainTexture;
                else if (matName == "MacaronBody")
                    m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Macaron_Albedo.png");
                m.SetFloat("_Smoothness", SmoothnessFor(matName));
                EditorUtility.SetDirty(m);
                Debug.Log($"[Phase1] マテリアル同期: {matName} → {m.color} tex={(m.mainTexture ? m.mainTexture.name : "なし")}");
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    private static float SmoothnessFor(string materialName)
    {
        if (materialName.Contains("Choco")) return 0.7f;                                    // チョコがけ: つやつや
        if (materialName.Contains("Pink") || materialName.Contains("Macaron")) return 0.62f; // シェル: 陶器風
        if (materialName.Contains("Cream") || materialName.Contains("Whip")) return 0.5f;    // クリーム: 半つや
        return 0.42f;
    }

    private static Material GetOrCreateMaterial(string path, string shaderName, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildStage()
    {
        var stage = new GameObject("Stage");

        Material counterMat = GetOrCreateMaterial("Assets/Materials/Counter.mat", "Universal Render Pipeline/Lit", new Color(0.93f, 0.90f, 0.83f)); // モックの暖色系大理石に寄せる
        Material lineMat = GetOrCreateMaterial("Assets/Materials/LaunchLine.mat", "Universal Render Pipeline/Unlit", new Color(0.96f, 0.55f, 0.55f)); // モックの淡いピンク赤

        // モック準拠の細長カウンター（幅 3.6 × 奥行 9 の「滑走路」形状）。奥側を 2° 低く傾ける
        GameObject counter = CreateBox(stage.transform, "Counter", new Vector3(0, -0.25f, 2.0f), new Vector3(3.6f, 0.5f, 9f), counterMat, visible: true, collider: true);
        counter.transform.rotation = Quaternion.Euler(2f, 0f, 0f);

        // 透明壁（左右・奥・手前）
        CreateBox(stage.transform, "WallLeft", new Vector3(-1.9f, 1.5f, 2.0f), new Vector3(0.2f, 4f, 9f), null, visible: false, collider: true);
        CreateBox(stage.transform, "WallRight", new Vector3(1.9f, 1.5f, 2.0f), new Vector3(0.2f, 4f, 9f), null, visible: false, collider: true);
        CreateBox(stage.transform, "WallBack", new Vector3(0, 1.5f, 6.6f), new Vector3(4.0f, 4f, 0.2f), null, visible: false, collider: true);
        CreateBox(stage.transform, "WallFront", new Vector3(0, 1.5f, -2.6f), new Vector3(4.0f, 4f, 0.2f), null, visible: false, collider: true);

        // 発射ライン（見た目のみ。傾斜した天面より少し上に浮かせる）
        CreateBox(stage.transform, "LaunchLine", new Vector3(0, 0.16f, -1.8f), new Vector3(3.6f, 0.02f, 0.05f), lineMat, visible: true, collider: false);
    }

    private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool visible, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (visible)
            go.GetComponent<Renderer>().sharedMaterial = mat;
        else
        {
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }
        if (!collider) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        return go;
    }

    private static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        // モック準拠の構図 + 軽いドリーズーム（0.5m 引き + 望遠）で手前スイーツの誇張を抑える
        // ※これ以上引くと手前縁の向こう側（カウンター前面）が画面下に映り込むので注意
        cam.transform.position = new Vector3(0, 4.1f, -4.4f);
        cam.transform.rotation = Quaternion.Euler(36.5f, 0f, 0f);
        cam.fieldOfView = 58f;
        // 店内背景（Phase 3）までのつなぎとして暖色クリームの単色背景
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.94f, 0.87f, 0.78f);
    }

    private static void SetupLight()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            // ほぼ真上からの光。保持中スイーツの影が真下に落ち、高さと狙い位置の手がかりになる
            l.transform.rotation = Quaternion.Euler(75f, 15f, 0f);
            l.color = new Color(1.0f, 0.96f, 0.90f); // 暖色（パティスリーの室内光）
            break;
        }

        // 環境光は暖色フラット。強すぎると色が白飛びしてのっぺりするので控えめに
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.47f, 0.45f);

        // 正面からの暖色フィルライト（モックの手前からの回り込み光を再現。影は落とさない）
        GameObject fillGo = GameObject.Find("FillLight");
        if (fillGo == null) fillGo = new GameObject("FillLight");
        Light fill = fillGo.GetComponent<Light>();
        if (fill == null) fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.35f;
        fill.color = new Color(1f, 0.86f, 0.82f);
        fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(28f, 205f, 0f);
    }

    private static SweetSpawner BuildLauncher(SweetData[] tiers)
    {
        var go = new GameObject("Launcher");
        // カウンター面上（傾斜面の z=-2.0 における表面高さ）。スイーツは半径分持ち上げて接地させる
        go.transform.position = new Vector3(0, 0.14f, -2.0f);

        var spawner = go.AddComponent<SweetSpawner>();
        spawner.tiers = tiers;

        Material lineMat = GetOrCreateMaterial("Assets/Materials/GuideLine.mat", "Universal Render Pipeline/Unlit", Color.white);
        var line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth = line.endWidth = 0.06f;
        line.sharedMaterial = lineMat;

        var ringGo = new GameObject("LandingRing");
        ringGo.transform.SetParent(go.transform, false);
        var ring = ringGo.AddComponent<LineRenderer>();
        ring.loop = true;
        ring.positionCount = 24;
        ring.startWidth = ring.endWidth = 0.05f;
        ring.sharedMaterial = lineMat;

        var input = go.AddComponent<InputHandler>();
        input.spawner = spawner;
        input.directionLine = line;
        input.landingRing = ring;
        return spawner;
    }

    private static void BuildGameManagerAndHud(SweetData[] tiers)
    {
        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        gmGo.AddComponent<MergeSystem>().tiers = tiers;

        var hud = new GameObject("HUD");
        var canvas = hud.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hud.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        gm.scoreText = CreateText(hud.transform, "ScoreText", "0", 96,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -60), size: new Vector2(600, 120),
            new Color(0.35f, 0.25f, 0.20f));

        gm.comboText = CreateText(hud.transform, "ComboText", "×1.5", 56,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -170), size: new Vector2(300, 70),
            new Color(0.91f, 0.45f, 0.35f));
        gm.comboText.gameObject.SetActive(false);

        CreateText(hud.transform, "NextLabel", "NEXT", 40,
            anchor: new Vector2(1f, 1f), pos: new Vector2(-95, -40), size: new Vector2(200, 50),
            new Color(0.35f, 0.25f, 0.20f));

        var nextGo = new GameObject("NextImage");
        nextGo.transform.SetParent(hud.transform, false);
        var image = nextGo.AddComponent<Image>();
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-40, -100);
        rt.sizeDelta = new Vector2(110, 110);
        gm.nextImage = image;

        gm.gameOverText = CreateText(hud.transform, "GameOverText", "GAME OVER\nTAP TO RETRY", 90,
            anchor: new Vector2(0.5f, 0.5f), pos: Vector2.zero, size: new Vector2(900, 400),
            new Color(0.91f, 0.30f, 0.24f));
        gm.gameOverText.gameObject.SetActive(false);
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize,
        Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        var rt = tmp.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }
}
