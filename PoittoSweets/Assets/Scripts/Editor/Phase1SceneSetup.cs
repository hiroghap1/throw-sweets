using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Game シーンを一から組み立てる（再実行可能）。
/// Phase 1 のプロトタイプ構築に加え、Phase 3 のルック（背景 / 大理石 / ライティング /
/// ポストプロセス / 顔 / HUD）もここで設定する。モック image.png が基準。
/// </summary>
public static class Phase1SceneSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";

    // Phase 1 プレースホルダー用のティア色（パステル寄り）。モデル未作成のティアで使う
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

    // ---- ルック用の定数（モック準拠）----
    private static readonly Color HudBrown = new(0.42f, 0.27f, 0.20f);
    private static readonly Color HudCream = new(0.99f, 0.95f, 0.88f);
    private static readonly Color HudPink = new(0.94f, 0.48f, 0.48f);

    // 顔クアッドの直径比（ArtSource/scripts/generate_face_atlas.py の QUAD と一致させる）
    private const float FaceQuadScale = 0.72f;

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
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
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

        ConfigureTextureImports();
        ConfigurePipelineAssets();
        CreateSweetPrefabs(tiers);

        // 再実行できるよう、生成済みオブジェクトは一度削除する
        foreach (string name in new[] { "Stage", "Launcher", "GameManager", "HUD", "FillLight", "NextPreviewRig" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
        }

        BuildStage();
        SetupCamera();
        SetupLight();
        SetupPostProcessing();
        BuildLauncher(tiers);
        NextPreview preview = BuildNextPreview();
        BuildGameManagerAndHud(tiers, preview);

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

    // ------------------------------------------------------------------
    // アセット設定
    // ------------------------------------------------------------------

    private static void ConfigureTextureImports()
    {
        ConfigureTexture("Assets/Textures/Environment/Backdrop.png", ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
        });
        ConfigureTexture("Assets/Textures/Environment/Marble_Albedo.png", ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.maxTextureSize = 1024;
        });
        ConfigureTexture("Assets/Textures/Environment/StudioEnv.png", ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.textureShape = TextureImporterShape.TextureCube;
            ti.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            ti.SetTextureSettings(settings);
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 512;
        });
        ConfigureTexture("Assets/Textures/FaceAtlas.png", ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 1024;
        });
        ConfigureTexture("Assets/UI/GuideDot.png", ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapModeU = TextureWrapMode.Repeat;
            ti.wrapModeV = TextureWrapMode.Clamp;
        });
        ConfigureSprite("Assets/UI/PauseButton.png", Vector4.zero);
        ConfigureSprite("Assets/UI/CardFrame.png", new Vector4(40, 40, 40, 40));
        ConfigureSprite("Assets/UI/CardInner.png", new Vector4(30, 30, 30, 30));
    }

    private static void ConfigureSprite(string path, Vector4 border)
    {
        ConfigureTexture(path, ti =>
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = border;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
        });
    }

    private static void ConfigureTexture(string path, Action<TextureImporter> configure)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            Debug.LogWarning($"[Phase1] テクスチャが見つかりません: {path}（ArtSource/scripts の生成スクリプトを実行してください）");
            return;
        }
        configure(ti);
        ti.SaveAndReimport();
    }

    // URP アセット（Mobile / PC）: ソフトシャドウ + 影の解像度・距離
    private static void ConfigurePipelineAssets()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            so.FindProperty("m_SupportsHDR").boolValue = true;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_ShadowDistance").floatValue = 22f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
        }
    }

    // ------------------------------------------------------------------
    // スイーツ Prefab
    // ------------------------------------------------------------------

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

        // 顔アトラス（アルファ切り抜きの Unlit）。全ティア共通。セル選択は SweetFace が MaterialPropertyBlock で行う
        var faceTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/FaceAtlas.png");
        Material faceMat = GetOrCreateMaterial("Assets/Materials/FaceAtlas.mat", "Universal Render Pipeline/Unlit", Color.white);
        faceMat.mainTexture = faceTex;
        faceMat.mainTextureScale = Vector2.one;
        faceMat.mainTextureOffset = Vector2.zero;
        faceMat.SetFloat("_AlphaClip", 1f);
        faceMat.EnableKeyword("_ALPHATEST_ON");
        faceMat.SetFloat("_Cutoff", 0.5f);
        if (faceTex == null)
            Debug.LogWarning("[Phase1] Assets/Textures/FaceAtlas.png が見つかりません。顔が表示されません");

        for (int i = 0; i < tiers.Length; i++)
        {
            SweetData data = tiers[i];
            Material mat = GetOrCreateMaterial($"Assets/Materials/Sweets/{data.name}.mat", "Universal Render Pipeline/Lit", TierColors[i]);
            mat.SetFloat("_Smoothness", 0.55f);

            // Blender モデル（直径 1m・原点中心）があればそれを使い、なければ色分け球
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Sweets/{data.name}.fbx");
            GameObject temp;
            SphereCollider col;
            if (model != null)
            {
                temp = new GameObject(data.name);
                GameObject visual = UnityEngine.Object.Instantiate(model, temp.transform);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                // Blender の FBX は Z-up → Y-up 変換の -90° X 回転をオブジェクトに持つ。それを保ったまま
                // 必要なら手前へ少し傾ける（物理は球コライダー + 回転フリーズなので見た目だけの調整）
                float tilt = data.tier == 1 ? 8f : 0f;
                visual.transform.localRotation = Quaternion.Euler(tilt, 0f, 0f) * model.transform.localRotation;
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
            UnityEngine.Object.DestroyImmediate(faceGo.GetComponent<MeshCollider>());
            faceGo.transform.SetParent(temp.transform, false);
            faceGo.transform.localPosition = new Vector3(0, 0, -0.52f);
            faceGo.transform.localScale = Vector3.one * FaceQuadScale;
            var faceRend = faceGo.GetComponent<MeshRenderer>();
            faceRend.sharedMaterial = faceMat;
            faceRend.shadowCastingMode = ShadowCastingMode.Off;
            faceRend.receiveShadows = false;
            faceGo.AddComponent<SweetFace>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"Assets/Prefabs/Sweets/{data.name}.prefab");
            UnityEngine.Object.DestroyImmediate(temp);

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
                Texture tex = mats[i].mainTexture;
                if (tex == null && ModelTextures.TryGetValue(matName, out string texPath))
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                m.mainTexture = tex;
                m.color = tex != null ? Color.white : mats[i].color;
                m.SetFloat("_Smoothness", SmoothnessFor(matName));
                EditorUtility.SetDirty(m);
                Debug.Log($"[Phase1] マテリアル同期: {matName} → {m.color} tex={(m.mainTexture ? m.mainTexture.name : "なし")}");
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    // FBX 側の画像参照が Unity で解決できなかった場合の、マテリアル名 → テクスチャの対応
    private static readonly System.Collections.Generic.Dictionary<string, string> ModelTextures = new()
    {
        { "MacaronBody", "Assets/Textures/Macaron_Albedo.png" },
        { "RollEnd", "Assets/Textures/RollEnd_Albedo.png" },
    };

    private static float SmoothnessFor(string materialName)
    {
        if (materialName.Contains("Choco") || materialName.Contains("Chip")) return 0.78f;    // チョコがけ: つやつや
        if (materialName.Contains("Berry")) return 0.72f;                                     // いちご: つや
        if (materialName.Contains("RollEnd") || materialName.Contains("Cake")) return 0.25f;  // スポンジ: マット
        if (materialName.Contains("Macaron") || materialName.Contains("Pink")) return 0.58f;  // シェル: 陶器風
        if (materialName.Contains("Cream") || materialName.Contains("Whip")) return 0.45f;    // クリーム: 半つや
        if (materialName.Contains("Puff")) return 0.38f;                                      // シュー生地: マット寄り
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

    // URP Unlit をアルファブレンド（半透明）に切り替える
    private static void MakeTransparentUnlit(Material mat)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
    }

    // ------------------------------------------------------------------
    // 舞台
    // ------------------------------------------------------------------

    private static void BuildStage()
    {
        var stage = new GameObject("Stage");

        // 大理石カウンター（モックの暖色クリーム大理石）
        Material counterMat = GetOrCreateMaterial("Assets/Materials/Counter.mat", "Universal Render Pipeline/Lit", Color.white);
        counterMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/Marble_Albedo.png");
        counterMat.mainTextureScale = new Vector2(1.5f, 4f);
        counterMat.SetFloat("_Smoothness", 0.42f);
        EditorUtility.SetDirty(counterMat);

        // 発射ライン（淡いピンク。HDR で少し光らせる）
        Material lineMat = GetOrCreateMaterial("Assets/Materials/LaunchLine.mat", "Universal Render Pipeline/Unlit", new Color(1.6f, 0.62f, 0.58f));

        // モック準拠の細長カウンター。天面は y = 0.14 - (z + 2) * tan(2°) の傾斜面（InputHandler.SurfaceY と一致）。
        // 手前は画面下端まで天面が続くよう z=-3.5 まで伸ばす（物理範囲は WallFront までで変わらない）
        GameObject counter = CreateBox(stage.transform, "Counter", new Vector3(0, -0.2324f, 1.5f), new Vector3(3.6f, 0.5f, 10f), counterMat, visible: true, collider: true);
        counter.transform.rotation = Quaternion.Euler(2f, 0f, 0f);

        // 透明壁（左右・奥・手前）
        CreateBox(stage.transform, "WallLeft", new Vector3(-1.9f, 1.5f, 2.0f), new Vector3(0.2f, 4f, 9f), null, visible: false, collider: true);
        CreateBox(stage.transform, "WallRight", new Vector3(1.9f, 1.5f, 2.0f), new Vector3(0.2f, 4f, 9f), null, visible: false, collider: true);
        CreateBox(stage.transform, "WallBack", new Vector3(0, 1.5f, 6.6f), new Vector3(4.0f, 4f, 0.2f), null, visible: false, collider: true);
        CreateBox(stage.transform, "WallFront", new Vector3(0, 1.5f, -2.6f), new Vector3(4.0f, 4f, 0.2f), null, visible: false, collider: true);

        // 発射ライン（見た目のみ。傾斜した天面より少し上に浮かせる）
        GameObject line = CreateBox(stage.transform, "LaunchLine", new Vector3(0, 0.155f, -1.8f), new Vector3(3.6f, 0.012f, 0.10f), lineMat, visible: true, collider: false);
        line.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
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
            UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        return go;
    }

    // ------------------------------------------------------------------
    // カメラ・背景・ライト・ポストプロセス
    // ------------------------------------------------------------------

    private static void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        // モック準拠の構図 + 軽いドリーズーム（0.5m 引き + 望遠）で手前スイーツの誇張を抑える
        cam.transform.position = new Vector3(0, 4.1f, -4.4f);
        cam.transform.rotation = Quaternion.Euler(38f, 0f, 0f); // 38° でモックの奥端（23%）と発射ライン（80%）が一致する
        cam.fieldOfView = 58f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.94f, 0.85f, 0.75f); // 背景板の外側（タブレット等の横長画面）用
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        // 店内背景: カメラ正面に固定したビルボード（モックから UI を消した画像）。
        // 縦 FOV にぴったり合わせ、幅は画像の比率（9:16）。縦長端末では左右が切れるだけ
        Transform old = cam.transform.Find("Backdrop");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        const float distance = 40f;
        float height = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "Backdrop";
        UnityEngine.Object.DestroyImmediate(backdrop.GetComponent<MeshCollider>());
        backdrop.transform.SetParent(cam.transform, false);
        backdrop.transform.localPosition = new Vector3(0f, 0f, distance);
        backdrop.transform.localRotation = Quaternion.identity;
        backdrop.transform.localScale = new Vector3(height * (1080f / 1920f), height, 1f);
        Material backdropMat = GetOrCreateMaterial("Assets/Materials/Backdrop.mat", "Universal Render Pipeline/Unlit", Color.white);
        backdropMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/Backdrop.png");
        EditorUtility.SetDirty(backdropMat);
        var br = backdrop.GetComponent<MeshRenderer>();
        br.sharedMaterial = backdropMat;
        br.shadowCastingMode = ShadowCastingMode.Off;
        br.receiveShadows = false;
    }

    private static void SetupLight()
    {
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            // キーライト: 右奥上の窓から。影は手前左へ短く落ちる（モック準拠）
            l.transform.rotation = Quaternion.Euler(58f, 200f, 0f);
            l.color = new Color(1.0f, 0.94f, 0.88f);
            l.intensity = 1.2f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.7f;
            l.shadowBias = 0.03f;
            l.shadowNormalBias = 0.5f;
            break;
        }

        // 環境光: 暖色の 3 色グラデーション（上=天井の光、横=壁、下=木の床）
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.82f, 0.76f, 0.70f);
        RenderSettings.ambientEquatorColor = new Color(0.64f, 0.54f, 0.47f);
        RenderSettings.ambientGroundColor = new Color(0.36f, 0.26f, 0.21f);
        RenderSettings.ambientIntensity = 1f;

        // 反射: 暖色スタジオ環境マップ（つや表現のため）
        var env = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/Textures/Environment/StudioEnv.png");
        if (env != null)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = env;
            RenderSettings.reflectionIntensity = 1f;
        }
        else
        {
            Debug.LogWarning("[Phase1] StudioEnv.png が Cubemap として読めません（インポート設定を確認）");
        }

        // フィルライト: 手前左からの淡いピンク（モックの回り込み光。影は落とさない）
        var fillGo = new GameObject("FillLight");
        Light fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.28f;
        fill.color = new Color(1f, 0.88f, 0.84f);
        fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(28f, 30f, 0f);
    }

    private static void SetupPostProcessing()
    {
        const string path = "Assets/Settings/GameVolumeProfile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }

        T Comp<T>() where T : VolumeComponent
        {
            if (profile.TryGet(out T c)) return c;
            c = profile.Add<T>(false);
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        var bloom = Comp<Bloom>();
        bloom.active = true;
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(1f, 0.94f, 0.86f));

        var tone = Comp<Tonemapping>();
        tone.active = true;
        tone.mode.Override(TonemappingMode.Neutral);

        var ca = Comp<ColorAdjustments>();
        ca.active = true;
        ca.postExposure.Override(0f);
        ca.contrast.Override(10f);
        ca.saturation.Override(10f);
        ca.colorFilter.Override(new Color(1f, 0.96f, 0.93f));

        var vig = Comp<Vignette>();
        vig.active = true;
        vig.color.Override(new Color(0.25f, 0.12f, 0.08f));
        vig.intensity.Override(0.2f);
        vig.smoothness.Override(0.4f);

        EditorUtility.SetDirty(profile);

        var volume = UnityEngine.Object.FindFirstObjectByType<Volume>();
        if (volume == null)
        {
            var go = new GameObject("Global Volume");
            volume = go.AddComponent<Volume>();
        }
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    // ------------------------------------------------------------------
    // ランチャー / NEXT プレビュー / HUD
    // ------------------------------------------------------------------

    private static SweetSpawner BuildLauncher(SweetData[] tiers)
    {
        var go = new GameObject("Launcher");
        // カウンター面上（傾斜面の z=-2.0 における表面高さ）。スイーツは半径分持ち上げて接地させる
        go.transform.position = new Vector3(0, 0.14f, -2.0f);

        var spawner = go.AddComponent<SweetSpawner>();
        spawner.tiers = tiers;

        // 弾道ガイド: 光る白ドットの点線（モック準拠）
        Material dotMat = GetOrCreateMaterial("Assets/Materials/GuideLine.mat", "Universal Render Pipeline/Unlit", new Color(1.8f, 1.7f, 1.6f, 0.95f));
        dotMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/GuideDot.png");
        MakeTransparentUnlit(dotMat);
        var line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth = line.endWidth = 0.15f;
        line.textureMode = LineTextureMode.Tile;
        line.sharedMaterial = dotMat;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;

        // 着地リング: 淡く光るピンク白
        Material ringMat = GetOrCreateMaterial("Assets/Materials/GuideRing.mat", "Universal Render Pipeline/Unlit", new Color(1.9f, 1.5f, 1.4f, 0.9f));
        MakeTransparentUnlit(ringMat);
        var ringGo = new GameObject("LandingRing");
        ringGo.transform.SetParent(go.transform, false);
        var ring = ringGo.AddComponent<LineRenderer>();
        ring.loop = true;
        ring.positionCount = 32;
        ring.startWidth = ring.endWidth = 0.05f;
        ring.sharedMaterial = ringMat;
        ring.shadowCastingMode = ShadowCastingMode.Off;
        ring.receiveShadows = false;

        var input = go.AddComponent<InputHandler>();
        input.spawner = spawner;
        input.directionLine = line;
        input.landingRing = ring;
        return spawner;
    }

    // NEXT 枠の 3D プレビュー（メインカメラの視野外 y=300 に置き、専用カメラで RT に描く）
    private static NextPreview BuildNextPreview()
    {
        const string rtPath = "Assets/UI/NextPreviewRT.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (rt == null)
        {
            rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { name = "NextPreviewRT" };
            AssetDatabase.CreateAsset(rt, rtPath);
        }

        var rig = new GameObject("NextPreviewRig");
        rig.transform.position = new Vector3(0f, 300f, 0f);
        var anchor = new GameObject("Anchor").transform;
        anchor.SetParent(rig.transform, false);

        var camGo = new GameObject("PreviewCamera");
        camGo.transform.SetParent(rig.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.6f, -1.75f);
        camGo.transform.LookAt(anchor.position + Vector3.up * 0.05f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 36f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 10f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.depth = -1f;
        cam.targetTexture = rt;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.renderShadows = false;

        var preview = rig.AddComponent<NextPreview>();
        preview.anchor = anchor;
        preview.previewCamera = cam;
        preview.displayDiameter = 1f;
        return preview;
    }

    private static void BuildGameManagerAndHud(SweetData[] tiers, NextPreview preview)
    {
        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        gmGo.AddComponent<MergeSystem>().tiers = tiers;
        gm.nextPreview = preview;

        var hud = new GameObject("HUD");
        var canvas = hud.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hud.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        hud.AddComponent<GraphicRaycaster>();

        Material scoreFont = CreateOutlineFontMaterial("Assets/UI/ScoreFont.mat", outlineWidth: 0.28f, dilate: 0.1f);
        Material labelFont = CreateOutlineFontMaterial("Assets/UI/LabelFont.mat", outlineWidth: 0.22f, dilate: 0.05f);

        // スコア（クリーム文字 + 茶色縁取り）
        gm.scoreText = CreateText(hud.transform, "ScoreText", "0", 140,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -40), size: new Vector2(760, 170), HudCream, scoreFont);
        gm.scoreText.fontStyle = FontStyles.Bold;

        gm.comboText = CreateText(hud.transform, "ComboText", "×1.5", 60,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -200), size: new Vector2(300, 80), HudPink, labelFont);
        gm.comboText.gameObject.SetActive(false);

        // ポーズボタン（左上のピンク丸）
        CreateImage(hud.transform, "PauseButton", "Assets/UI/PauseButton.png",
            anchor: new Vector2(0f, 1f), pos: new Vector2(35, -45), size: new Vector2(135, 135), Image.Type.Simple);

        // NEXT カード（右上）
        Image card = CreateImage(hud.transform, "NextCard", "Assets/UI/CardFrame.png",
            anchor: new Vector2(1f, 1f), pos: new Vector2(-45, -35), size: new Vector2(200, 245), Image.Type.Sliced);
        CreateText(card.transform, "NextLabel", "NEXT", 46,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -12), size: new Vector2(180, 60), HudCream, labelFont)
            .fontStyle = FontStyles.Bold;
        Image inner = CreateImage(card.transform, "NextInner", "Assets/UI/CardInner.png",
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -72), size: new Vector2(172, 158), Image.Type.Sliced);
        var rawGo = new GameObject("NextPreviewImage");
        rawGo.transform.SetParent(inner.transform, false);
        var raw = rawGo.AddComponent<RawImage>();
        raw.texture = preview.previewCamera.targetTexture;
        var rawRt = raw.rectTransform;
        rawRt.anchorMin = rawRt.anchorMax = rawRt.pivot = new Vector2(0.5f, 0.5f);
        rawRt.anchoredPosition = Vector2.zero;
        rawRt.sizeDelta = new Vector2(150, 150);

        gm.gameOverText = CreateText(hud.transform, "GameOverText", "GAME OVER\nTAP TO RETRY", 96,
            anchor: new Vector2(0.5f, 0.5f), pos: Vector2.zero, size: new Vector2(900, 400), HudPink, scoreFont);
        gm.gameOverText.gameObject.SetActive(false);
    }

    // TMP 既定フォントのマテリアルを複製し、縁取り付きにする
    private static Material CreateOutlineFontMaterial(string path, float outlineWidth, float dilate)
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = font.material.shader;
        mat.SetTexture(ShaderUtilities.ID_MainTex, font.material.GetTexture(ShaderUtilities.ID_MainTex));
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, HudBrown);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
        mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Image CreateImage(Transform parent, string name, string spritePath, Vector2 anchor, Vector2 pos, Vector2 size, Image.Type type)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.type = type;
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return image;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize,
        Vector2 anchor, Vector2 pos, Vector2 size, Color color, Material fontMaterial = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        if (fontMaterial != null) tmp.fontSharedMaterial = fontMaterial;
        var rt = tmp.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }
}
