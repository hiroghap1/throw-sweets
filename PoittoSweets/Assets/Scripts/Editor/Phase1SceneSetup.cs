using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
        new(0.66f, 0.87f, 0.70f), // T1 マカロン: ミント
        new(0.97f, 0.62f, 0.75f), // T2 マカロン: ピンク
        new(0.55f, 0.35f, 0.24f), // T3 チョコシュー: 茶
        new(0.98f, 0.80f, 0.80f), // T4 カップケーキ: ピンク
        new(0.96f, 0.82f, 0.53f), // T5 カップケーキ: チョコチップ
        new(0.96f, 0.66f, 0.70f), // T6 ロールケーキ: ピンク
        new(0.45f, 0.28f, 0.20f), // T7 ロールケーキ: チョコ
        new(1.00f, 0.95f, 0.88f), // T8 ショートケーキ: 白
        new(0.76f, 0.61f, 0.83f), // T9 デコレーション: 紫
        new(0.95f, 0.58f, 0.54f), // T10 ホールケーキ: サーモン
        new(0.91f, 0.30f, 0.24f), // T11 グランドいちご: 赤
    };

    // ---- ルック用の定数（モック準拠）----
    private static readonly Color HudBrown = new(0.29f, 0.16f, 0.09f);
    private static readonly Color HudCream = new(0.99f, 0.95f, 0.88f);
    private static readonly Color HudPink = new(0.94f, 0.48f, 0.48f);

    // 顔クアッドの直径比（ArtSource/scripts/generate_face_atlas.py の QUAD と一致させる）
    private const float FaceQuadScale = 0.72f;

    // 2D スプライト化したティア（ArtSource/scripts/generate_sweet_sprites.py）。載っていないティアは従来の 3D 仮モデル
    // quad = 絵を貼る板の大きさ、top = 絵の上端の高さ（どちらも直径比。生成スクリプトの値と一致させる）、shadow = 接地影の倍率
    private static readonly System.Collections.Generic.Dictionary<int, (string[] names, float quad, float top, float shadow)> SweetSprites = new()
    {
        { 0, (new[] { "Rainbow_Macaron" }, 1f / 0.92f, 0.47f, 1f) }, // アイテムの「虹色マカロン」
        { 1, (new[] { "T01_Macaron_Mint" }, 1f / 0.92f, 0.47f, 1f) },
        { 2, (new[] { "T02_Macaron_Pink" }, 1f / 0.92f, 0.47f, 1f) },
        { 3, (new[] { "T03_ChocoPuff" }, 1f / 0.92f, 0.47f, 1f) },
        { 4, (new[] { "T04_Cupcake_Pink" }, 1.6f, 0.57f, 0.85f) },
        { 5, (new[] { "T05_Cupcake_Choco" }, 1.6f, 0.67f, 0.85f) },
        { 6, (new[] { "T06_RollCake_Pink" }, 1.35f, 0.64f, 0.95f) },
        { 7, (new[] { "T07_RollCake_Choco" }, 1.35f, 0.64f, 0.95f) },
        { 8, (new[] { "T08_Shortcake" }, 1.2f, 0.47f, 0.95f) },
        { 9, (new[] { "T09_DecorationCake" }, 1.36f, 0.49f, 1f) },
        { 10, (new[] { "T10_WholeCake" }, 1.12f, 0.47f, 1f) },
        { 11, (new[] { "T11_GrandCake" }, 1.08f, 0.47f, 1f) },
    };
    // 基本セットのほかのお菓子（SweetSets.All の id ごと。0 番 = 図鑑のおまけ、1〜11 = 育つ順）。quad と top は生成スクリプト（generate_wagashi_sprites.py）が最後に出す値
    private static readonly System.Collections.Generic.Dictionary<string, (string name, float quad, float top, float shadow)[]> SetSprites = new()
    {
        ["Wagashi"] = new[]
        {
            ("T00_Matcha", 1.04f, 0.39f, 0.8f), ("T01_Konpeito", 1.08f, 0.50f, 0.85f), ("T02_Sakuramochi", 1.04f, 0.44f, 0.95f), ("T03_Uguisumochi", 1.04f, 0.31f, 0.95f),
            ("T04_Daifuku", 1.04f, 0.39f, 1f), ("T05_Dorayaki", 1.04f, 0.49f, 0.95f), ("T06_Mizumanju", 1.04f, 0.43f, 0.95f), ("T07_Taiyaki", 1.16f, 0.34f, 1f),
            ("T08_Dango", 1.20f, 0.56f, 0.9f), ("T09_Nerikiri", 1.04f, 0.47f, 0.95f), ("T10_Anmitsu", 1.12f, 0.53f, 0.8f), ("T11_Kohaku", 1.08f, 0.51f, 1f),
        },
    };
    private static string SetPicture(SweetSets.Set set) => $"Assets/UI/Sets/Set_{(set.id == "" ? "Basic" : set.id)}.png";
    private static readonly string[] CatNames = { "Milk", "Caramel", "Cookie", "Cocoa" }; // Stages の cat の番号順。4 匹め（ココア）は、お話にだけ出る
    private static string CatPath(string name) => $"Assets/Textures/Cats/Cat_{name}.png";

    // 箱（ArtSource/scripts/generate_box_sprites.py）。ステージで使う中身だけ読み込む
    private const float BoxQuad = 1.6f; // 絵を貼る板の大きさ（直径比。生成スクリプトの QUAD と一致させる）
    private static int[] BoxTiers => Stages.All.Concat(DailyMenu.All).Concat(DailyMenu.Special).SelectMany(s => s.boxes).Select(b => b.tier).Distinct().ToArray();
    private static string BoxPath(int tier) => $"Assets/Textures/Sweets/Box_T{tier:00}.png";

    private static string SweetSpritePath(string name) => $"Assets/Textures/Sweets/{name}.png";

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
        if (tiers.Length != TierColors.Length)
        {
            Debug.LogError($"[Phase1] SweetData が {TierColors.Length} 件見つかりません（{tiers.Length} 件）。先に「プロジェクト初期セットアップ」を実行してください");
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
        foreach (string name in new[] { "Stage", "Launcher", "GameManager", "HUD", "FillLight", "NextPreviewRig", "EventSystem", "MergeEffect", "Sound", "Music" })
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
        BuildMergeEffect();
        BuildSound();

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

    // お店の時間（昼・夕方・夜）と、そのときのテーブルクロス。ShopTime.looks の順
    private static readonly string[] ShopTimes = { "", "_Evening", "_Night" };
    private static readonly string[] Cloths = { "Pink", "Mint", "Night" };
    private static string ShopPath(string name) => $"Assets/Resources/Shops/{name}.png";
    private static string ShopPicture(Shops.Shop shop) => $"Assets/UI/Shops/Shop_{(shop.id == "" ? "Strawberry" : shop.id)}.png";
    private static string StoryPath(string name) => $"Assets/UI/Stories/{name}.png"; // generate_story_pictures.py
    private static string EnvPath(string name) => $"Assets/Textures/Environment/{name}.png";
    private static Texture2D LoadEnv(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(EnvPath(name));

    private static void ConfigureTextureImports()
    {
        foreach (string time in ShopTimes)
        ConfigureTexture(EnvPath("Backdrop" + time), ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Mirror; // 絵の外側は折り返して埋める（CameraFit.BackdropMargin）
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
        });
        foreach (string time in ShopTimes)
            ConfigureTexture(EnvPath("BackCake" + time), ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            });
        foreach (string cloth in Cloths)
            foreach (string part in new[] { "_End", "_Tile" })
                ConfigureTexture(EnvPath("Cloth" + cloth + part), ti =>
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.alphaIsTransparency = false; // 透明部の色は generate_cloth.py で塗ってある
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.mipmapEnabled = true;
                    ti.wrapModeU = TextureWrapMode.Clamp;
                    ti.wrapModeV = part == "_Tile" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    ti.filterMode = FilterMode.Trilinear;
                    ti.anisoLevel = 8;
                    ti.maxTextureSize = 2048;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                });
        foreach (Shops.Shop shop in Shops.All.Skip(1)) // Resources/Shops の絵。店内は Backdrop、クロスは Cloth と同じ扱い
        {
            foreach (string time in ShopTimes)
                ConfigureTexture(ShopPath(shop.id + time), ti =>
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.mipmapEnabled = false;
                    ti.wrapMode = TextureWrapMode.Mirror;
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.maxTextureSize = 4096;
                });
            foreach (string part in new[] { "_End", "_Tile", "Night_End", "Night_Tile" })
                ConfigureTexture(ShopPath($"Cloth{shop.id}{part}"), ti =>
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.alphaIsTransparency = false;
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.mipmapEnabled = true;
                    ti.wrapModeU = TextureWrapMode.Clamp;
                    ti.wrapModeV = part.EndsWith("_Tile") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    ti.filterMode = FilterMode.Trilinear;
                    ti.anisoLevel = 8;
                    ti.maxTextureSize = 2048;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                });
            if (System.IO.File.Exists(ShopPath("Awning" + shop.id))) ConfigureSprite(ShopPath("Awning" + shop.id), Vector4.zero);
        }
        foreach (Shops.Shop shop in Shops.All) ConfigureSprite(ShopPicture(shop), Vector4.zero);
        foreach (SweetSets.Set set in SweetSets.All) ConfigureSprite(SetPicture(set), Vector4.zero);
        foreach (string scene in Stories.All.Select(s => s.scene).Distinct()) // お話の場面。読むときだけ読みこむ
            ConfigureTexture($"Assets/Resources/Stories/{scene}.png", ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            });
        foreach (string name in Enumerable.Range(0, Stories.All.Length).Select(i => $"Story_{i}").Concat(new[] { "Frame", "Arrow", "Shooting" })) ConfigureSprite(StoryPath(name), Vector4.zero);
        ConfigureTexture(StoryPath("Plate"), ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = false;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        });
        ConfigureTexture(EnvPath("LaunchLine"), ti =>
        {
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.wrapModeU = TextureWrapMode.Repeat;
            ti.wrapModeV = TextureWrapMode.Clamp;
            ti.anisoLevel = 4;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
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
        foreach (string path in SweetSprites.Values.SelectMany(v => v.names).Concat(SetSprites.SelectMany(s => s.Value.Select(a => $"{s.Key}/{a.name}"))).Select(SweetSpritePath))
            ConfigureTexture(path, ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = false; // 透明部の色は生成スクリプト側で広げ済み
                ti.mipmapEnabled = true;
                ti.mipMapsPreserveCoverage = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Trilinear;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            });
        // お客さんの猫（UI）と、カウンターの仕掛け
        foreach (string path in CatNames.Select(CatPath).Concat(BoxTiers.Select(BoxPath)).Concat(new[] { SweetSpritePath("Pudding"), SweetSpritePath("Mouse"), SweetSpritePath("Bee"), SweetSpritePath("Honey"), SweetSpritePath("Penguin"), SweetSpritePath("PlateTop"), SweetSpritePath("PlateStand"), SweetSpritePath("PlateGloss") }))
            ConfigureTexture(path, ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Trilinear;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            });
        foreach (string path in new[] { "Assets/Textures/Environment/SoftShadow.png", "Assets/Textures/Environment/GuideGlow.png", "Assets/Textures/Environment/GuideRing.png",
                     "Assets/Textures/Effects/Star.png", "Assets/Textures/Effects/Glow.png", "Assets/Textures/Effects/Flash.png", "Assets/Textures/Effects/Rays.png" })
            ConfigureTexture(path, ti =>
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            });
        foreach (string name in new[] { "Swap", "Sparkle", "Heart", "Paper", "Rays", "Logo" }) ConfigureSprite($"Assets/UI/{name}.png", Vector4.zero);
        foreach (string file in System.IO.Directory.GetFiles("Assets/UI/Panels", "*.png")) // generate_panels.py
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(file);
            ConfigureSprite(PanelPath(name), name.StartsWith("Button") ? new Vector4(ButtonBorder, 0, ButtonBorder, 0) : name.StartsWith("Tile") ? Vector4.one * TileBorder : Vector4.zero);
            ConfigureTexture(PanelPath(name), ti =>
            {
                ti.spritePixelsPerUnit = 100f * PanelScale;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ; // ゆるいグラデーションに段を出さない
                ti.mipmapEnabled = name.StartsWith("Star") || name is "Check" or "Palm" or "Lock"; // 小さくも使う
            });
        }
        foreach (string file in System.IO.Directory.GetFiles("Assets/UI/Choco", "*.png")) // render_choco.py
        {
            ConfigureSprite(file, Vector4.zero);
            ConfigureTexture(file, ti =>
            {
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.mipmapEnabled = !file.EndsWith("Box.png");
            });
        }
        foreach (string name in new[] { "Paw", "Gift" }) // 大きな絵を小さくも使うので、縮小用の絵も持つ
        {
            ConfigureSprite($"Assets/UI/{name}.png", Vector4.zero);
            ConfigureTexture($"Assets/UI/{name}.png", ti => ti.mipmapEnabled = true);
        }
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
            so.FindProperty("m_RenderScale").floatValue = 1f; // 2D の絵をぼかさない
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
        physMat.dynamicFriction = 0f; // 大理石の上をすべり、奥へ詰まっていく（InputHandler.PullDegrees）
        physMat.staticFriction = 0f;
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

        Material spriteMat = GetOrCreateMaterial("Assets/Materials/SweetSprite.mat", "Universal Render Pipeline/Unlit", Color.white);
        MakeTransparentUnlit(spriteMat);
        Material shadowMat = GetOrCreateMaterial("Assets/Materials/SweetShadow.mat", "Universal Render Pipeline/Unlit", Color.white);
        shadowMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/SoftShadow.png");
        MakeTransparentUnlit(shadowMat, -50); // 影は必ずお菓子とガイドの下

        SweetData[] all = tiers.Append(LoadRainbow()).Concat(LoadSets(tiers)).ToArray();
        for (int i = 0; i < all.Length; i++)
        {
            SweetData data = all[i];
            string folder = data.set == 0 ? "" : SweetSets.All[data.set].id + "/";
            (string[] names, float quad, float top, float shadow) art = default;
            if (data.set > 0)
            {
                var look = SetSprites[SweetSets.All[data.set].id][data.tier];
                art = (new[] { folder + look.name }, look.quad, look.top, look.shadow);
            }
            Texture2D[] sprites = data.set > 0 || SweetSprites.TryGetValue(data.tier, out art)
                ? art.names.Select(SweetSpritePath).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Where(t => t != null).ToArray()
                : Array.Empty<Texture2D>();
            if (data.set > 0 && sprites.Length == 0) Debug.LogError($"[Phase1] お菓子の絵がありません: {art.names[0]}");
            Material mat = null; // 絵が無いときの、色分けの球に使う
            if (data.set == 0)
            {
                mat = GetOrCreateMaterial($"Assets/Materials/Sweets/{data.name}.mat", "Universal Render Pipeline/Lit", TierColors[i % TierColors.Length]);
                mat.SetFloat("_Smoothness", 0.55f);
            }

            // Blender モデル（直径 1m・原点中心）があればそれを使い、なければ色分け球
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Sweets/{data.name}.fbx");
            GameObject temp;
            SphereCollider col;
            if (sprites.Length > 0)
            {
                temp = new GameObject(data.name);
                col = temp.AddComponent<SphereCollider>();
            }
            else if (model != null)
            {
                temp = new GameObject(data.name);
                GameObject visual = UnityEngine.Object.Instantiate(model, temp.transform);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                // Blender の FBX は Z-up → Y-up 変換の -90° X 回転をオブジェクトに持つ。それを保ったまま
                // 必要なら手前へ少し傾ける（物理は球コライダー + 回転フリーズなので見た目だけの調整）
                float tilt = data.tier <= 2 ? 8f : 0f;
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
            rb.interpolation = RigidbodyInterpolation.Interpolate; // 物理は毎秒 50 回、画面は 60 回（FrameRate）。間を補わないとカクつく
            rb.freezeRotation = true; // モデルは転がさない。移動は大理石上の「すべり」で表現

            temp.AddComponent<SweetController>().data = data;

            var faceGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            faceGo.name = "Face";
            UnityEngine.Object.DestroyImmediate(faceGo.GetComponent<MeshCollider>());
            faceGo.transform.SetParent(temp.transform, false);
            faceGo.transform.localPosition = new Vector3(0, 0, -0.52f);
            faceGo.transform.localScale = Vector3.one * (sprites.Length > 0 ? art.quad : FaceQuadScale);
            var faceRend = faceGo.GetComponent<MeshRenderer>();
            faceRend.sharedMaterial = sprites.Length > 0 ? spriteMat : faceMat;
            faceRend.shadowCastingMode = ShadowCastingMode.Off;
            faceRend.receiveShadows = false;
            var face = faceGo.AddComponent<SweetFace>();
            face.spriteVariants = sprites;
            if (sprites.Length > 0) face.spriteTop = art.top;

            var shadowGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowGo.name = "Shadow";
            UnityEngine.Object.DestroyImmediate(shadowGo.GetComponent<MeshCollider>());
            shadowGo.transform.SetParent(temp.transform, false);
            shadowGo.transform.localScale = new Vector3(1.30f, 0.98f, 1f) * (sprites.Length > 0 ? art.shadow : 1f);
            var shadowRend = shadowGo.GetComponent<MeshRenderer>();
            shadowRend.sharedMaterial = shadowMat;
            shadowRend.shadowCastingMode = ShadowCastingMode.Off;
            shadowRend.receiveShadows = false;
            shadowGo.AddComponent<SweetShadow>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"Assets/Prefabs/Sweets/{folder}{data.name}.prefab");
            UnityEngine.Object.DestroyImmediate(temp);

            data.prefab = prefab;
            EditorUtility.SetDirty(data);
        }
        CreateBoxPrefab(physMat, spriteMat, shadowMat, tiers.Length);
        CreateToyPrefab<Pudding>(PuddingPrefabPath, "Pudding", 1.9f, 0.85f, physMat, spriteMat, shadowMat);
        CreateToyPrefab<ToyMouse>(MousePrefabPath, "Mouse", 2.0f, 0.9f, physMat, spriteMat, shadowMat);
        CreateHoneyPrefab(spriteMat);
        CreatePlatePrefab(spriteMat);
    }

    // 基本セットのほかのお菓子。大きさ・重さ・点数は基本セットから写す。遊ぶときに SweetSets が Resources から読みこむ
    private static System.Collections.Generic.IEnumerable<SweetData> LoadSets(SweetData[] tiers)
    {
        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
        Folder("Assets/Resources", "Sets");
        for (int s = 1; s < SweetSets.All.Length; s++)
        {
            SweetSets.Set set = SweetSets.All[s];
            Folder("Assets/Resources/Sets", set.id);
            Folder("Assets/Prefabs/Sweets", set.id);
            for (int tier = 0; tier < set.sweets.Length; tier++)
            {
                string path = $"Assets/Resources/Sets/{set.id}/T{tier:00}.asset";
                var data = AssetDatabase.LoadAssetAtPath<SweetData>(path);
                if (data == null) AssetDatabase.CreateAsset(data = ScriptableObject.CreateInstance<SweetData>(), path);
                SweetData same = tiers[Mathf.Max(tier, 1) - 1];
                (data.set, data.tier, data.displayName) = (s, tier, set.sweets[tier]);
                (data.radius, data.mass, data.scoreOnMerge, data.dropWeight) = (same.radius, same.mass, same.scoreOnMerge, same.dropWeight);
                yield return data;
            }
        }
    }

    // ティア 0 = 虹色マカロン。大きさと重さはピンクのマカロンと同じ。合成の順番には入らないので、別のフォルダに置く
    private static SweetData LoadRainbow()
    {
        const string folder = "Assets/ScriptableObjects/Items", path = folder + "/Rainbow.asset";
        var data = AssetDatabase.LoadAssetAtPath<SweetData>(path);
        if (data != null) return data;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Items");
        data = ScriptableObject.CreateInstance<SweetData>();
        data.tier = 0;
        data.displayName = Items.Info[(int)Items.Kind.Rainbow].name;
        data.radius = 0.325f;
        data.mass = 1.1f;
        data.dropWeight = 0f;
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    private const string BoxPrefabPath = "Assets/Prefabs/GiftBox.prefab";

    // お菓子の入った箱。動かないので Rigidbody は付けない
    private static void CreateBoxPrefab(PhysicsMaterial physMat, Material spriteMat, Material shadowMat, int tierCount)
    {
        var temp = new GameObject("GiftBox");
        temp.transform.localScale = Vector3.one * (GiftBox.Size * 2f);
        temp.AddComponent<SphereCollider>().sharedMaterial = physMat;
        var box = temp.AddComponent<GiftBox>();
        box.art = CreateBoard(temp.transform, "Art", Vector3.one * BoxQuad, spriteMat);
        CreateBoard(temp.transform, "Shadow", new Vector3(1.30f, 0.98f, 1f), shadowMat).gameObject.AddComponent<SweetShadow>();
        box.pictures = new Texture2D[tierCount];
        foreach (int tier in BoxTiers) box.pictures[tier - 1] = AssetDatabase.LoadAssetAtPath<Texture2D>(BoxPath(tier));
        PrefabUtility.SaveAsPrefabAsset(temp, BoxPrefabPath);
        UnityEngine.Object.DestroyImmediate(temp);
    }

    private const string PuddingPrefabPath = "Assets/Prefabs/Pudding.prefab", MousePrefabPath = "Assets/Prefabs/ToyMouse.prefab";

    // 顔のある仕掛け（ArtSource/scripts/generate_obstacle_sprites.py）。quad = 絵を貼る板の大きさ、shadow = 接地影の倍率
    private static void CreateToyPrefab<T>(string path, string art, float quad, float shadow, PhysicsMaterial physMat, Material spriteMat, Material shadowMat) where T : Obstacle
    {
        var temp = new GameObject(typeof(T).Name);
        temp.AddComponent<SphereCollider>().sharedMaterial = physMat;
        var face = CreateBoard(temp.transform, "Face", Vector3.one * quad, spriteMat).gameObject.AddComponent<SweetFace>();
        face.spriteVariants = new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath(art)) };
        CreateBoard(temp.transform, "Shadow", new Vector3(1.30f, 0.98f, 1f) * shadow, shadowMat).gameObject.AddComponent<SweetShadow>();
        T toy = temp.AddComponent<T>();
        if (toy is Pudding pudding) pudding.face = face;
        if (toy is ToyMouse mouse)
        {
            mouse.face = face;
            temp.transform.localScale = Vector3.one * (ToyMouse.Size * 2f);
            var rb = temp.GetComponent<Rigidbody>();
            rb.isKinematic = true; // お菓子に押されず、自分で走る
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
        PrefabUtility.SaveAsPrefabAsset(temp, path);
        UnityEngine.Object.DestroyImmediate(temp);
    }

    private const string HoneyPrefabPath = "Assets/Prefabs/Honey.prefab";

    // はちみつの水たまりと、そこにいるハチ。当たり判定は無い
    private static void CreateHoneyPrefab(Material spriteMat)
    {
        Material mat = GetOrCreateMaterial("Assets/Materials/Honey.mat", "Universal Render Pipeline/Unlit", Color.white);
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Honey"));
        MakeTransparentUnlit(mat, -55); // クロスとリボンの線より上、お菓子の影より下
        var temp = new GameObject("Honey");
        var honey = temp.AddComponent<Honey>();
        honey.art = CreateBoard(temp.transform, "Art", new Vector3(1f, 1f, 1f) * (Honey.Radius * 2f * 1.34f), mat).transform; // 絵の水たまりは、板の 4 分の 3 ほど
        var bee = new GameObject("Bee");
        bee.transform.SetParent(temp.transform, false);
        bee.transform.localScale = Vector3.one * 0.52f;
        honey.bee = bee.transform;
        honey.beeFace = CreateBoard(bee.transform, "Face", Vector3.one * 2f, spriteMat).gameObject.AddComponent<SweetFace>();
        honey.beeFace.spriteVariants = new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Bee")) };
        PrefabUtility.SaveAsPrefabAsset(temp, HoneyPrefabPath);
        UnityEngine.Object.DestroyImmediate(temp);
    }

    private const string PlatePrefabPath = "Assets/Prefabs/SpinPlate.prefab";

    // くるくるお皿と、そばにいるペンギン。台・回る絵・つやの 3 枚を重ねる。当たり判定は無い
    private static void CreatePlatePrefab(Material spriteMat)
    {
        var temp = new GameObject("SpinPlate");
        var plate = temp.AddComponent<SpinPlate>();
        Transform Layer(string name, Transform parent, float height, int order)
        {
            Material mat = GetOrCreateMaterial($"Assets/Materials/{name}.mat", "Universal Render Pipeline/Unlit", Color.white);
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath(name));
            MakeTransparentUnlit(mat, order); // クロスとリボンの線より上、お菓子の影より下
            Transform board = CreateBoard(parent, name, Vector3.one * (SpinPlate.Radius * 2f / 0.85f), mat).transform; // 絵のお皿は、板の 85%
            board.localPosition = Vector3.up * height;
            return board;
        }
        plate.stand = Layer("PlateStand", temp.transform, 0.005f, -58);
        plate.top = Layer("PlateTop", temp.transform, SpinPlate.Thickness, -57);
        plate.gloss = Layer("PlateGloss", temp.transform, SpinPlate.Thickness, -56);
        var penguin = new GameObject("Penguin");
        penguin.transform.SetParent(temp.transform, false);
        penguin.transform.localScale = Vector3.one * 0.72f;
        plate.penguin = penguin.transform;
        plate.penguinFace = CreateBoard(penguin.transform, "Face", Vector3.one * 2f, spriteMat).gameObject.AddComponent<SweetFace>();
        plate.penguinFace.spriteVariants = new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Penguin")) };
        PrefabUtility.SaveAsPrefabAsset(temp, PlatePrefabPath);
        UnityEngine.Object.DestroyImmediate(temp);
    }

    // 絵を貼る板
    private static MeshRenderer CreateBoard(Transform parent, string name, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        var rend = go.GetComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return rend;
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
        if (mat.shader.name != shaderName) mat.shader = Shader.Find(shaderName);
        mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // URP Unlit をアルファブレンド（半透明）に切り替える
    private static void MakeTransparentUnlit(Material mat, int queueOffset = 0)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetFloat("_QueueOffset", queueOffset); // URP は再読み込み時にこの値から描画順を作り直す
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
    }

    // ------------------------------------------------------------------
    // 舞台
    // ------------------------------------------------------------------

    private static void BuildStage()
    {
        var stage = new GameObject("Stage");

        // カウンターの見た目は背景画像に描かれている。ここでは当たり判定だけを、絵の遠近に合わせて置く。
        // 天面は y = 0.14 - (z + 2) * tan(2°)（InputHandler.SurfaceY と一致）
        GameObject counter = CreateBox(stage.transform, "Counter", Vector3.zero, new Vector3(8f, 0.5f, 16f), null, visible: false, collider: true);
        Quaternion slope = Quaternion.Euler(InputHandler.SlopeDegrees, 0f, 0f);
        const float centerZ = 2.5f;
        counter.transform.rotation = slope;
        counter.transform.position = new Vector3(0f, InputHandler.SurfaceY(centerZ), centerZ) - slope * Vector3.up * 0.25f;

        // 透明壁。手前は画面の端、奥はカウンターの縁に沿わせる（お菓子が画面外や床の上に出ない）
        for (int side = -1; side <= 1; side += 2)
        {
            string n = side < 0 ? "Left" : "Right";
            CreateWall(stage.transform, "WallFront" + n, new Vector2(1.36f * side, -2.7f), new Vector2(FarHalfWidth * side, WallBendZ), side);
            CreateWall(stage.transform, "WallBack" + n, new Vector2(FarHalfWidth * side, WallBendZ), new Vector2(FarHalfWidth * side, 8.4f), side);
        }
        GameObject back = CreateBox(stage.transform, "WallBack", new Vector3(0, 1.5f, 8.15f), new Vector3(6f, 5f, 0.2f), null, visible: false, collider: true);
        back.AddComponent<BackCake>();
        CreateBox(stage.transform, "WallFront", new Vector3(0, 1.5f, -2.7f), new Vector3(6f, 5f, 0.2f), null, visible: false, collider: true);

        // テーブルクロス: 奥の端と、手前へくり返す部分。長さは generate_cloth.py と合わせる
        const float width = 4.6f, end = 1.15f, tile = 2.3f, far = 11.7f; // 奥のケーキの下を通って、カウンターの端まで
        const int tiles = 7;
        CreateCloth(stage.transform, "ClothEnd", "ClothPink_End", width, end, far - end * 0.5f, 1);
        CreateCloth(stage.transform, "ClothTile", "ClothPink_Tile", width, tile * tiles, far - end - tile * tiles * 0.5f, tiles);

        // 発射ライン（リボンの絵をカウンター面に寝かせる）
        Material lineMat = GetOrCreateMaterial("Assets/Materials/LaunchLine.mat", "Universal Render Pipeline/Unlit", Color.white);
        lineMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/LaunchLine.png");
        const float ribbon = 0.3f;
        lineMat.mainTextureScale = new Vector2(8f / ribbon, 1f);
        MakeTransparentUnlit(lineMat, -60);
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Quad);
        line.name = "LaunchLine";
        UnityEngine.Object.DestroyImmediate(line.GetComponent<MeshCollider>());
        line.transform.SetParent(stage.transform);
        line.transform.position = new Vector3(0f, InputHandler.SurfaceY(-1.8f) + 0.005f, -1.8f);
        line.transform.rotation = Quaternion.Euler(90f + InputHandler.SlopeDegrees, 0f, 0f);
        line.transform.localScale = new Vector3(8f, ribbon, 1f);
        var lineRend = line.GetComponent<Renderer>();
        lineRend.sharedMaterial = lineMat;
        lineRend.shadowCastingMode = ShadowCastingMode.Off;
        lineRend.receiveShadows = false;
    }

    private static void CreateCloth(Transform parent, string name, string texture, float width, float length, float z, int repeat)
    {
        Material mat = GetOrCreateMaterial($"Assets/Materials/{name}.mat", "Poitto/Scenery", Color.white);
        SetScenery(mat, LoadEnv(texture), new Vector2(1f, repeat), Vector2.zero);
        SetAlphaBlend(mat, -80); // 奥のケーキ・リボン・影・お菓子より先
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(0f, InputHandler.SurfaceY(z) + 0.002f, z);
        go.transform.rotation = Quaternion.Euler(90f + InputHandler.SlopeDegrees, 0f, 0f);
        go.transform.localScale = new Vector3(width, length / Mathf.Cos(InputHandler.SlopeDegrees * Mathf.Deg2Rad), 1f);
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    // 奥のケーキの切り抜きを、背景の絵とぴったり同じ場所に、クロスより手前（影やお菓子より後ろ）で重ねる
    private static Renderer CreateBackCake(Transform backdrop)
    {
        Texture2D cut = LoadEnv("BackCake");
        Material mat = GetOrCreateMaterial("Assets/Materials/BackCake.mat", "Poitto/Scenery", Color.white);
        SetScenery(mat, cut, Vector2.one, Vector2.zero);
        SetAlphaBlend(mat, -70);
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "BackCake";
        UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        go.transform.SetParent(backdrop.parent, false);
        Texture2D room = LoadEnv("Backdrop");
        const float nearer = 0.995f; // 背景の板のすぐ手前
        Vector3 picture = backdrop.localScale / CameraFit.BackdropMargin * nearer; // 板のうち、絵そのものの大きさ
        var middle = new Vector2((CakeRect.x + CakeRect.width * 0.5f) / room.width - 0.5f, 0.5f - (CakeRect.y + CakeRect.height * 0.5f) / room.height);
        go.transform.localScale = new Vector3(picture.x * CakeRect.width / room.width, picture.y * CakeRect.height / room.height, 1f);
        go.transform.localPosition = new Vector3(picture.x * middle.x, picture.y * middle.y, backdrop.localPosition.z * nearer);
        if (cut.width != CakeRect.width || cut.height != CakeRect.height) Debug.LogError($"[Phase1] BackCake.png の大きさ {cut.width}x{cut.height} と CakeRect が違います");
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
        GameObject.Find("WallBack").GetComponent<BackCake>().picture = go.transform;
        return rend;
    }

    // 背景の絵（画素、左上が原点）の中での切り抜きの範囲。generate_backdrop_times.py の CAKE × K
    private static readonly Rect CakeRect = new(673, 549, 543, 481);

    private static void SetAlphaBlend(Material mat, int queueOffset)
    {
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
    }

    private static void SetScenery(Material mat, Texture texture, Vector2 scale, Vector2 offset)
    {
        foreach (string slot in new[] { "_MainTex", "_NextTex" }) mat.SetTexture(slot, texture);
        mat.mainTextureScale = scale;
        mat.mainTextureOffset = offset;
        EditorUtility.SetDirty(mat);
    }

    private const float FarHalfWidth = InputHandler.FarHalfWidth;
    private const float WallBendZ = 2.3f;

    // 上から見た線分 a→b（x, z）を内側の面とする壁
    private static void CreateWall(Transform parent, string name, Vector2 a, Vector2 b, int side)
    {
        const float thickness = 0.4f;
        Vector3 from = new(a.x, 1.5f, a.y), to = new(b.x, 1.5f, b.y);
        GameObject wall = CreateBox(parent, name, Vector3.zero, new Vector3(thickness, 5f, Vector3.Distance(from, to)), null, visible: false, collider: true);
        wall.transform.rotation = Quaternion.LookRotation(to - from);
        wall.transform.position = (from + to) * 0.5f + wall.transform.right * (side * thickness * 0.5f);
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
        // 背景画像のカウンターから逆算した位置と角度（地平線・縁の開き・発射ラインの高さ・お菓子の大きさが一致する）
        cam.transform.position = new Vector3(0, 4.10f, -5.12f);
        cam.transform.rotation = Quaternion.Euler(31.26f, 0f, 0f);
        cam.fieldOfView = 58f;
        if (!cam.TryGetComponent(out CameraFit _)) cam.gameObject.AddComponent<CameraFit>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.94f, 0.85f, 0.75f); // 背景板の外側（タブレット等の横長画面）用
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        // 店内背景: カメラ正面に固定したビルボード（モックから UI を消した画像）。
        // 中央の 941x1672 がモックの画面にあたり、その外側は端末比率ちがい用の描き足し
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
        backdrop.transform.localScale = new Vector3(height * (1255f / 1672f), height * (2060f / 1672f), 1f) * CameraFit.BackdropMargin;
        Material backdropMat = GetOrCreateMaterial("Assets/Materials/Backdrop.mat", "Poitto/Scenery", Color.white);
        SetScenery(backdropMat, LoadEnv("Backdrop"), Vector2.one * CameraFit.BackdropMargin, Vector2.one * ((1f - CameraFit.BackdropMargin) * 0.5f));
        backdropMat.renderQueue = (int)RenderQueue.Geometry;
        var br = backdrop.GetComponent<MeshRenderer>();
        br.sharedMaterial = backdropMat;
        br.shadowCastingMode = ShadowCastingMode.Off;
        br.receiveShadows = false;

        var time = GameObject.Find("Stage").AddComponent<ShopTime>();
        time.backdrop = br;
        time.cake = CreateBackCake(backdrop.transform);
        time.clothEnd = GameObject.Find("ClothEnd").GetComponent<Renderer>();
        time.clothTile = GameObject.Find("ClothTile").GetComponent<Renderer>();
        time.looks = ShopTimes.Select((t, i) => new ShopTime.Look { backdrop = LoadEnv("Backdrop" + t), cake = LoadEnv("BackCake" + t), clothEnd = LoadEnv($"Cloth{Cloths[i]}_End"), clothTile = LoadEnv($"Cloth{Cloths[i]}_Tile") }).ToArray();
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

        // 背景もお菓子も色の仕上がった絵なので、画面全体の色補正はかけない（かけると二重補正でくすむ）
        // 無効化するだけだと既定プロファイル側の設定が効いてしまうので、「なし」で明示的に上書きする
        var tone = Comp<Tonemapping>();
        tone.active = true;
        tone.mode.Override(TonemappingMode.None);
        var ca = Comp<ColorAdjustments>();
        ca.active = true;
        ca.postExposure.Override(0f);
        ca.contrast.Override(0f);
        ca.saturation.Override(0f);
        ca.colorFilter.Override(Color.white);
        var vig = Comp<Vignette>();
        vig.active = true;
        vig.intensity.Override(0f);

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

        // 弾道ガイド: ピンクににじむ白い丸の点線と、着地リング。積み上がったお菓子に隠れないよう、いちばん手前に描く
        Material dotMat = GetOrCreateMaterial("Assets/Materials/GuideLine.mat", "Universal Render Pipeline/Unlit", Color.white);
        dotMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/GuideGlow.png");
        MakeTransparentUnlit(dotMat, 11);
        var dotsGo = new GameObject("GuideDots");
        dotsGo.transform.SetParent(go.transform, false);
        var dots = dotsGo.AddComponent<GuideDots>();
        var dotsRend = dotsGo.GetComponent<MeshRenderer>();
        dotsRend.sharedMaterial = dotMat;
        dotsRend.shadowCastingMode = ShadowCastingMode.Off;
        dotsRend.receiveShadows = false;

        Material ringMat = GetOrCreateMaterial("Assets/Materials/GuideRing.mat", "Universal Render Pipeline/Unlit", Color.white);
        ringMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/GuideRing.png");
        MakeTransparentUnlit(ringMat, 10);
        var ringGo = new GameObject("LandingRing");
        ringGo.transform.SetParent(go.transform, false);
        var ring = ringGo.AddComponent<LineRenderer>();
        ring.loop = true;
        ring.positionCount = 64;
        ring.startWidth = ring.endWidth = 0.17f;
        ring.alignment = LineAlignment.TransformZ; // カウンター面に寝かせる
        ringGo.transform.rotation = Quaternion.Euler(90f + InputHandler.SlopeDegrees, 0f, 0f);
        ring.sharedMaterial = ringMat;
        ring.shadowCastingMode = ShadowCastingMode.Off;
        ring.receiveShadows = false;

        var input = go.AddComponent<InputHandler>();
        input.spawner = spawner;
        input.guideDots = dots;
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
        cam.backgroundColor = new Color(1f, 0.97f, 0.92f, 0f); // 後ろのクッションを透かす。半透明の絵の縁が黒ずまないよう、色はカードに合わせる
        cam.allowHDR = false; // HDR だと透明が残らない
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
        gm.launchLine = GameObject.Find("LaunchLine").GetComponent<Renderer>();

        var hud = new GameObject("HUD");
        var canvas = hud.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hud.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        hud.AddComponent<GraphicRaycaster>();
        hud.AddComponent<HudFit>();
        hud.AddComponent<PauseMenu>(); // 各パネルの × が「戻る」を呼ぶので、先に作る

        hudFont = CreateJapaneseFont();
        Material scoreFont = CreateOutlineFontMaterial("Assets/UI/ScoreFont.mat", outlineWidth: 0.26f, dilate: 0.24f, hudFont);
        Material labelFont = hudFont.material;
        // 明るい文字は、下にやわらかい影をつけて、ボタンから浮いて見せる
        creamFont = CreateOutlineFontMaterial("Assets/UI/LabelFont.mat", outlineWidth: 0f, dilate: 0.06f, hudFont);
        creamFont.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        creamFont.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.52f, 0.14f, 0.18f, 0.55f));
        creamFont.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        creamFont.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
        creamFont.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
        creamFont.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);

        // スコア（クリーム文字 + 茶色縁取り）
        gm.scoreText = CreateText(hud.transform, "ScoreText", "0", 140,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -40), size: new Vector2(540, 170), HudCream, scoreFont);
        gm.scoreText.enableAutoSizing = true; // 桁が増えたら縮め、両脇のボタンとカードに重ねない
        gm.scoreText.fontSizeMin = 70;
        gm.scoreText.fontSizeMax = 140;
        gm.scoreText.textWrappingMode = TextWrappingModes.NoWrap;
        gm.scoreText.characterSpacing = 4f; // 太らせた文字どうしの縁取りが重ならないように

        // 連続合成の倍率（中央だと奥のケーキの苺に重なるので、ポーズボタンの下に置く）
        gm.comboText = CreateText(hud.transform, "ComboText", "×1.5", 84,
            anchor: new Vector2(0f, 1f), pos: new Vector2(8, -188), size: new Vector2(190, 100), new Color(1f, 0.84f, 0.45f), scoreFont);
        gm.comboText.gameObject.SetActive(false);

        // ポーズボタン（左上のピンク丸）
        Image pauseImage = CreateImage(hud.transform, "PauseButton", PanelPath("Pause_Button"),
            anchor: new Vector2(0f, 1f), pos: new Vector2(26, -36), size: new Vector2(152, 152), Image.Type.Simple);

        // NEXT カード（右上）
        Image card = CreatePuff(hud.transform, "NextCard", "Next", new Vector2(1f, 1f), new Vector2(-45, -35), new Vector2(200, 245));
        CreateText(card.transform, "NextLabel", Words.Next, 40,
            anchor: new Vector2(0.5f, 1f), pos: new Vector2(0, -18), size: new Vector2(160, 52), HudCream, labelFont);
        RectTransform inner = CreateRect(card.transform, "NextInner", new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(162, 157));
        var rawGo = new GameObject("NextPreviewImage");
        rawGo.transform.SetParent(inner, false);
        var raw = rawGo.AddComponent<RawImage>();
        raw.texture = preview.previewCamera.targetTexture;
        raw.raycastTarget = false;
        var rawRt = raw.rectTransform;
        rawRt.anchorMin = rawRt.anchorMax = rawRt.pivot = new Vector2(0.5f, 0.5f);
        rawRt.anchoredPosition = Vector2.zero;
        rawRt.sizeDelta = new Vector2(150, 150);

        // NEXT をタップすると手元と入れ替え。残りの回数をカードの下端に出す
        var spawner = UnityEngine.Object.FindFirstObjectByType<SweetSpawner>();
        AddButton(card, spawner.Swap);
        spawner.nextCard = inner;
        Image badge = CreatePuff(card.transform, "SwapBadge", "ButtonGreen", new Vector2(0.5f, 0f), new Vector2(0, -44), new Vector2(156, 66));
        badge.raycastTarget = true; // 印を押しても、親の NEXT カードのボタンとして働く
        spawner.swapBadge = Picture(badge);
        spawner.swapOn = LoadPanel("ButtonGreen");
        spawner.swapOff = LoadPanel("ButtonGray");
        CreateImage(badge.transform, "Icon", "Assets/UI/Swap.png", new Vector2(0.5f, 0.5f), new Vector2(-34, 0), new Vector2(54, 54), Image.Type.Simple).color = HudCream;
        spawner.swapText = CreateText(badge.transform, "Count", "×3", 42, new Vector2(0.5f, 0.5f), new Vector2(37, 1), new Vector2(72, 60), HudCream, labelFont);
        FitText(spawner.swapText, 26, 42); // 2 けたでも矢印に重ならないように

        var flow = gmGo.AddComponent<StageFlow>();
        BuildOrderHud(hud, flow, labelFont);
        flow.playOnly = new[] { pauseImage.gameObject, card.gameObject };
        flow.boxPrefab = AssetDatabase.LoadAssetAtPath<GiftBox>(BoxPrefabPath);
        flow.puddingPrefab = AssetDatabase.LoadAssetAtPath<Pudding>(PuddingPrefabPath);
        flow.honeyPrefab = AssetDatabase.LoadAssetAtPath<Honey>(HoneyPrefabPath);
        flow.platePrefab = AssetDatabase.LoadAssetAtPath<SpinPlate>(PlatePrefabPath);
        flow.mousePrefab = AssetDatabase.LoadAssetAtPath<ToyMouse>(MousePrefabPath);
        var partner = gmGo.AddComponent<PartnerMode>();
        partner.flow = flow;
        partner.spawner = spawner;
        partner.heartOn = LoadPanel("HeartOn");
        partner.heartOff = LoadPanel("HeartOff");
        BuildResultPanel(hud, flow, partner, scoreFont, labelFont);
        BuildSelectPanel(hud, flow, tiers, scoreFont, labelFont);
        BuildModePicker(hud, flow, tiers, scoreFont, labelFont);
        BuildIntroPanel(hud, flow, scoreFont, labelFont);
        Zukan zukan = hud.AddComponent<Zukan>();
        TitleView title = BuildTitle(hud, flow, zukan);

        ItemBar items = BuildItems(hud, flow, spawner, scoreFont, labelFont);
        BuildEncore(hud, flow, spawner, scoreFont, labelFont);
        BuildPauseMenu(hud, pauseImage, title, zukan, scoreFont, labelFont);
        BuildHowTo(hud, title, tiers, scoreFont, labelFont);
        BuildAbout(hud, title.about, scoreFont, labelFont);
        BuildPartnerPicker(hud, title, scoreFont);
        BuildStampCard(hud, title, items, scoreFont, labelFont);
        BuildChocoBox(hud, title, tiers, items, flow, scoreFont, labelFont);
        BuildShopPicker(hud, title.shops, scoreFont);
        BuildStories(hud, title.picker, partner, scoreFont);
        title.choco.book = partner.book;
        BuildZukan(hud, zukan, tiers, scoreFont, labelFont);
        Tutorial tutorial = BuildTutorial(hud, flow);
        partner.talk = tutorial;
        partner.rainbow = items.rainbow;
        BuildZukanToast(hud, zukan, tutorial, labelFont);
        BuildTimeAttack(hud, flow, spawner, tutorial, scoreFont, labelFont);
        BuildUiFx(hud, flow, scoreFont);
        foreach (Image x in hud.GetComponentsInChildren<Image>(true).Where(i => i.name.EndsWith("Close"))) x.transform.SetAsLastSibling(); // カードに座る猫より手前
        foreach (Squish button in hud.GetComponentsInChildren<Squish>(true)) button.sound = ButtonSound(button.name);
        items.paw = CreateImage(flow.flyLayer, "Paw", "Assets/UI/Paw.png", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 1500), Image.Type.Simple).rectTransform;
        items.paw.pivot = new Vector2(0.5f, (2f + 0.68f) / 3f); // 肉球の真ん中
        hud.AddComponent<SafeAreaTop>().targets = new[]
        {
            gm.scoreText.rectTransform, gm.comboText.rectTransform, pauseImage.rectTransform, card.rectTransform,
            (RectTransform)flow.orderCard.transform, (RectTransform)flow.throwsCard.transform, (RectTransform)flow.cat.transform, tutorial.bubble, zukan.toast, title.choco.pill,
        }.Concat(items.buttons.Select(b => (RectTransform)b.root.transform)).ToArray();
    }

    // TMP 既定フォントのマテリアルを複製し、縁取り付きにする
    // 一時停止メニュー: 暗幕の上に NEXT カードと同じ見た目のカードを出す
    private static void BuildPauseMenu(GameObject hud, Image pauseImage, TitleView title, Zukan zukan, Material scoreFont, Material labelFont)
    {
        var (veil, inner, _) = CreatePanel(hud, "PausePanel", "Pause", Words.Pause, new Vector2(680, 1120), scoreFont);

        var menu = hud.GetComponent<PauseMenu>();
        menu.panel = veil.gameObject;
        menu.pauseButton = pauseImage.rectTransform;
        menu.title = title;
        menu.zukan = zukan;
        menu.otherButtons = new[] { "NextCard", "SwapBadge", "RainbowButton", "PawButton" }.Select(n => GameObject.Find(n).GetComponent<RectTransform>()).ToArray();
        AddButton(pauseImage, menu.Pause);
        AddButton(CreateMenuButton(inner, "ResumeButton", Words.Resume, 346, "Pink", labelFont), menu.Resume);
        AddButton(CreateMenuButton(inner, "RetryButton", Words.Retry, 182, "Green", labelFont), menu.Retry);
        Image stages = CreateMenuButton(inner, "StagesButton", Words.ToStages, 18, "Caramel", labelFont);
        AddButton(stages, menu.ToStages);
        menu.menuLabel = ButtonLabel(stages);
        var mid = new Vector2(0.5f, 0.5f);
        Image how = CreateSmallButton(inner, "PauseHowToButton", TitleView.HowToTitle, "Pink", new Vector2(-121, -146), new Vector2(232, 124), 40, labelFont);
        AddButton(how, title.OpenHowTo);
        Image book = CreateSmallButton(inner, "PauseZukanButton", Zukan.Short, "Green", new Vector2(121, -146), new Vector2(232, 124), 46, labelFont);
        AddButton(book, zukan.Open);
        zukan.marks = zukan.marks.Append(CreateNew(book.transform, new Vector2(88, 56))).ToArray();
        CreateSoundToggle(inner, "PauseMusic", SoundToggle.Kind.Music, mid, new Vector2(-172, -322), 154);
        CreateSoundToggle(inner, "PauseSound", SoundToggle.Kind.Effects, mid, new Vector2(0, -322), 154);
        CreateSoundToggle(inner, "PauseVibration", SoundToggle.Kind.Vibration, mid, new Vector2(172, -322), 154);
        veil.gameObject.SetActive(false);

        var events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // タイトル: 奥のケーキの下にロゴ、手前に猫 3 びき。並べ方は画面の形で変わるので TitleView が決める
    private static TitleView BuildTitle(GameObject hud, StageFlow flow, Zukan zukan)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var title = hud.AddComponent<TitleView>();
        title.panel = Layer(hud.transform, "TitlePanel");
        title.awning = CreateImage(title.panel, "Awning", PanelPath("Awning"), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1232, 560), Image.Type.Simple).rectTransform;
        title.cast = CreateRect(title.panel, "Cats", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        title.cast.pivot = new Vector2(0.5f, 0f);
        title.cats = new[] { 0, 2, 1 }.Select((coat, i) => // まん中の 1 ぴきは少し手前
        {
            var at = new Vector2((i == 2 ? 0 : i * 2 - 1) * 305, i == 2 ? -26 : 34);
            float size = i == 2 ? 410 : 360;
            RawImage shadow = CreateRaw(title.cast, $"Shadow{i}", at + new Vector2(size * 0.03f, size * 0.03f), 0);
            shadow.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/SoftShadow.png");
            shadow.rectTransform.sizeDelta = new Vector2(size * 0.88f, size * 0.26f);
            CatView cat = CreateCat(title.cast, $"TitleCat{i}", coat, mid, at, size, pet: true);
            return cat;
        }).ToArray();

        // 上から: 今日のおやつの札、START と おねだり、小さなボタン
        const float bannerHeight = 136f;
        title.zukan = zukan;
        title.buttons = CreateRect(title.panel, "Buttons", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(600, TitleView.ButtonsHeight + bannerHeight + 14f));
        RectTransform Low(Image image) // 下の端からの高さで置く（いちばん上の札を出さないとき、ほかの段がずれないように）
        {
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            return rt;
        }
        Image banner = CreatePuff(title.buttons, "TitleDailyButton", "TileHoney", mid, new Vector2(0, TitleView.ButtonsHeight + 14f + bannerHeight * 0.5f), new Vector2(842, bannerHeight));
        Low(banner);
        title.daily = banner.gameObject.AddComponent<DailyBanner>();
        title.daily.icon = CreateRaw(banner.transform, "Icon", new Vector2(-328, 4), 132);
        CreateText(banner.transform, "Title", DailyMenu.Title, 34, mid, new Vector2(-6, 36), new Vector2(480, 46), HudPink);
        title.daily.label = CreateText(banner.transform, "Name", DailyMenu.Themes[1], 56, mid, new Vector2(-6, -20), new Vector2(500, 76), HudBrown);
        FitText(title.daily.label, 36, 56);
        title.daily.gift = CreateImage(banner.transform, "Gift", "Assets/UI/Gift.png", mid, new Vector2(330, 4), Vector2.one * 128, Image.Type.Simple).rectTransform;
        title.daily.check = CreateImage(banner.transform, "Check", PanelPath("Check"), mid, new Vector2(330, 0), Vector2.one * 92, Image.Type.Simple).gameObject;
        AddButton(banner, flow.PlayDaily);

        Image start = CreatePuff(title.buttons, "TitleStartButton", "ButtonPink", mid, new Vector2(-216, 178), new Vector2(410, 156));
        CreateText(start.transform, "Label", Words.Start, 70, mid, new Vector2(0, 5), new Vector2(380, 110), HudCream);
        AddButton(start, title.Begin);
        title.startButton = Low(start);
        Image partner = CreatePuff(title.buttons, "TitlePartnerButton", "ButtonGreen", mid, new Vector2(216, 178), new Vector2(410, 156));
        CreateText(partner.transform, "Label", PartnerMode.Short, 62, mid, new Vector2(0, 5), new Vector2(380, 110), HudCream).textWrappingMode = TextWrappingModes.NoWrap;
        title.partnerButton = Low(partner);
        title.picker = hud.AddComponent<PartnerPicker>();
        title.picker.fresh = CreateNew(partner.transform, new Vector2(166, 66));
        AddButton(partner, title.picker.Open);
        Image how = CreateSmallButton(title.buttons, "TitleHowToButton", TitleView.HowToTitle, "Caramel", new Vector2(-321, 44), new Vector2(202, 88), 33, null);
        title.howToButton = Low(how);
        AddButton(how, title.OpenHowTo);
        Image book = CreateSmallButton(title.buttons, "TitleZukanButton", Zukan.Short, "Green", new Vector2(-107, 44), new Vector2(202, 88), 40, null);
        title.zukanButton = Low(book);
        AddButton(book, zukan.Open);
        zukan.marks = new[] { CreateNew(book.transform, new Vector2(74, 38)) };
        Image stamps = CreateSmallButton(title.buttons, "TitleStampButton", StampCard.Short, "Pink", new Vector2(107, 44), new Vector2(202, 88), 38, null);
        Low(stamps);
        title.stampButton = stamps.gameObject;
        title.stamps = hud.AddComponent<StampCard>();
        AddButton(stamps, title.stamps.Open);
        Image shop = CreateSmallButton(title.buttons, "TitleShopButton", Shops.Title, "Blue", new Vector2(321, 44), new Vector2(202, 88), 40, null);
        Low(shop);
        title.shopButton = shop.gameObject;
        title.shops = hud.AddComponent<ShopPicker>();
        title.shops.mark = CreateNew(shop.transform, new Vector2(74, 38));
        title.shops.markText = title.shops.mark.GetComponentInChildren<TextMeshProUGUI>();
        flow.shops = title.shops;
        AddButton(shop, title.shops.Open);
        title.choco = BuildChocoButton(hud, title.panel);
        title.awningArt = title.awning.GetComponent<Image>();
        title.awningBase = title.awningArt.sprite;

        title.sweet = CreateRaw(title.panel, "TossedSweet", Vector2.zero, 190);
        title.help = (RectTransform)CreateHelp(title.panel, new Vector2(0.5f, 1f), Vector2.zero).transform;
        Image info = CreateImage(title.panel, "InfoButton", PanelPath("Info"), new Vector2(0.5f, 1f), Vector2.zero, Vector2.one * 104, Image.Type.Simple);
        info.rectTransform.pivot = mid;
        title.infoButton = info.rectTransform;
        title.about = hud.AddComponent<About>();
        AddButton(info, title.about.Open);
        RectTransform cover = Layer(title.panel, "Cover");
        title.cover = cover.gameObject.AddComponent<Image>();
        title.cover.color = TitleView.LaunchColor;
        title.logo = CreateImage(title.panel, "Logo", "Assets/UI/Logo.png", mid, Vector2.zero, new Vector2(960, 513), Image.Type.Simple).rectTransform;
        title.panel.gameObject.SetActive(false);
        return title;
    }

    // あそびかた: 絵と短いことばで 4 つ
    private static void BuildHowTo(GameObject hud, TitleView title, SweetData[] tiers, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var (veil, inner, _) = CreatePanel(hud, "HowToPanel", "HowTo", TitleView.HowToTitle, new Vector2(860, 1500), scoreFont);
        title.howToPanel = veil.gameObject;
        title.howToCard = (RectTransform)inner.parent;
        for (int i = 0; i < TitleView.HowTo.Length; i++)
        {
            Image row = CreatePuff(inner, $"HowTo{i}", "TileRose", mid, new Vector2(0, 502 - i * 250), new Vector2(706, 232));
            CreateText(row.transform, "Text", TitleView.HowTo[i], 40, mid, new Vector2(138, 0), new Vector2(420, 190), HudBrown).textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform art = CreateRect(row.transform, "Picture", mid, new Vector2(-206, 0), new Vector2(270, 200));
            switch (i)
            {
                case 0: // なぞって、はなす
                    for (int d = 0; d < 4; d++)
                    {
                        RawImage dot = CreateRaw(art, $"Dot{d}", new Vector2(-12 + d * 30, 10 + d * 24), 46 - d * 6);
                        dot.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/GuideGlow.png");
                    }
                    StageFlow.SetIcon(CreateRaw(art, "Sweet", new Vector2(-62, -22), 128), tiers[1]);
                    CreatePalm(art, new Vector2(4, -56), 112);
                    break;
                case 1: // ミント + ミント → ピンク
                    StageFlow.SetIcon(CreateRaw(art, "A", new Vector2(-92, 34), 92), tiers[0]);
                    StageFlow.SetIcon(CreateRaw(art, "B", new Vector2(-92, -46), 92), tiers[0]);
                    CreateText(art, "Arrow", "→", 60, mid, new Vector2(-12, -4), new Vector2(80, 80), HudPink);
                    StageFlow.SetIcon(CreateRaw(art, "C", new Vector2(74, -4), 136), tiers[1]);
                    break;
                case 2: // 食べたい猫
                    CatView cat = CreateCat(art, "Cat", 0, mid, new Vector2(-50, -98), 210);
                    cat.mood = CatView.Mood.Want;
                    StageFlow.SetIcon(CreateRaw(art, "Sweet", new Vector2(82, -30), 104), tiers[2]);
                    break;
                default: // 線より手前（下）にたまったお菓子
                    RawImage line = CreateRaw(art, "Line", new Vector2(0, 26), 0);
                    line.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/LaunchLine.png");
                    line.rectTransform.sizeDelta = new Vector2(250, 34);
                    line.uvRect = new Rect(0f, 0f, 250f / 34f, 1f);
                    for (int k = 0; k < 2; k++)
                    {
                        RawImage icon = CreateRaw(art, $"Sweet{k}", new Vector2(k == 0 ? -52 : 58, k == 0 ? -22 : -34), k == 0 ? 116 : 100);
                        StageFlow.SetIcon(icon, tiers[k == 0 ? 2 : 0]);
                        Rect uv = icon.uvRect;
                        icon.uvRect = new Rect(uv.x + 0.5f, uv.y - 0.5f, uv.width, uv.height); // こまった顔
                    }
                    break;
            }
        }
        Image ok = CreateMenuButton(inner, "HowToOkButton", "OK", -528, "Pink", labelFont);
        AddButton(ok, title.CloseHowTo);
        Image tryIt = CreateMenuButton(inner, "TryButton", TitleView.TryLabel, -528, "Green", labelFont);
        AddButton(tryIt, title.Try);
        foreach (var (button, x) in new[] { (ok, 176f), (tryIt, -176f) })
        {
            button.rectTransform.sizeDelta = new Vector2(330, 130);
            Picture(button).rectTransform.sizeDelta = new Vector2(330 + PanelPad * 2f, 130 + PanelPad * 2f);
            button.rectTransform.anchoredPosition = new Vector2(x, -528);
            button.transform.Find("Label").GetComponent<TextMeshProUGUI>().fontSize = 50;
        }
        title.tryButton = tryIt.gameObject;
        veil.gameObject.SetActive(false);
    }

    // このアプリについて: バージョンの番号、プライバシーポリシー、権利表示
    private static void BuildAbout(GameObject hud, About about, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var (veil, inner, _) = CreatePanel(hud, "AboutPanel", "Gift", About.Title, new Vector2(760, 1120), scoreFont);
        about.panel = veil.gameObject;
        about.card = (RectTransform)inner.parent;
        CreateImage(inner, "Logo", "Assets/UI/Logo.png", mid, new Vector2(0, 304), new Vector2(430, 230), Image.Type.Simple);
        about.version = CreateText(inner, "Version", About.Version, 32, mid, new Vector2(0, 160), new Vector2(600, 50), HudBrown);
        Image policy = CreatePuff(inner, "PolicyButton", "ButtonPink", mid, new Vector2(0, 58), new Vector2(570, 120));
        policy.gameObject.AddComponent<CanvasGroup>();
        about.policyLabel = CreateText(policy.transform, "Label", About.Policy, 46, mid, new Vector2(0, 4), new Vector2(510, 90), HudCream, labelFont);
        FitText(about.policyLabel, 28, 46);
        AddButton(policy, about.OpenPolicy);
        about.policy = policy.GetComponent<Button>();
        Image tile = CreatePuff(inner, "Credits", "TileHoney", mid, new Vector2(0, -222), new Vector2(616, 380));
        FitText(CreateText(tile.transform, "Text", About.Credits, 27, mid, Vector2.zero, new Vector2(572, 344), HudBrown), 18, 27);
        veil.gameObject.SetActive(false);
    }

    // 相方の猫を選ぶ。1 ぴきずつ、ことば・得意わざ・仲良しのハート
    private static void BuildPartnerPicker(GameObject hud, TitleView title, Material scoreFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        PartnerPicker picker = title.picker;
        var (veil, inner, _) = CreatePanel(hud, "PartnerPanel", "HowTo", PartnerMode.Title, new Vector2(860, 1500), scoreFont);
        picker.panel = veil.gameObject;
        picker.card = (RectTransform)inner.parent;
        picker.heartOn = LoadPanel("HeartOn");
        picker.heartOff = LoadPanel("HeartOff");
        FitText(CreateText(inner, "Rule", PartnerMode.Rule, 42, mid, new Vector2(0, 550), new Vector2(690, 120), HudBrown), 28, 42);
        string[] tags = { "ButtonPink", "ButtonGreen", "ButtonCaramel" };
        picker.rows = Enumerable.Range(0, Stages.CatNames.Length).Select(i =>
        {
            Image row = CreatePuff(inner, $"Partner{i}", "TileRose", mid, new Vector2(0, 318 - i * 338), new Vector2(706, 318));
            CatView cat = CreateCat(row.transform, "Cat", i, mid, new Vector2(-218, -140), 318, pet: true);
            Image tag = CreatePuff(row.transform, "Name", tags[i], mid, new Vector2(126, 104), new Vector2(270, 72));
            CreateText(tag.transform, "Text", Stages.CatNames[i], 42, mid, new Vector2(0, 3), new Vector2(260, 64), HudCream);
            FitText(CreateText(row.transform, "About", PartnerMode.About[i], 34, mid, new Vector2(132, 14), new Vector2(412, 104), HudBrown), 24, 34);
            var line = new PartnerPicker.Row
            {
                cat = cat,
                hearts = CreateHearts(row.transform, new Vector2(126, -74), 58, 56),
                note = CreateText(row.transform, "Note", "", 28, mid, new Vector2(126, -126), new Vector2(424, 44), HudBrown),
            };
            FitText(line.note, 20, 28);
            AddButton(row, picker.Pick, i);
            return line;
        }).ToArray();
        CreateHelp(picker.card, new Vector2(0.5f, 1f), new Vector2(262, 80));
        picker.bestText = CreateText(inner, "Best", "", 36, mid, new Vector2(-150, -576), new Vector2(400, 60), HudBrown);
        FitText(picker.bestText, 24, 36);
        Image stories = CreateSmallButton(inner, "StoryShelfButton", Stories.Short, "Blue", new Vector2(212, -576), new Vector2(286, 104), 46, null);
        var shelf = hud.AddComponent<StoryShelf>();
        shelf.picker = picker;
        shelf.mark = CreateNew(stories.transform, new Vector2(112, 46));
        AddButton(stories, shelf.Open);
        veil.gameObject.SetActive(false);
    }

    // ログインスタンプ: 3 つずつ 2 段と、いっぱいになる 7 日めの大きな升目
    private static void BuildStampCard(GameObject hud, TitleView title, ItemBar items, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        StampCard stamps = title.stamps;
        var (veil, inner, _) = CreatePanel(hud, "StampPanel", "Gift", StampCard.Title, new Vector2(760, 1120), scoreFont);
        stamps.panel = veil.gameObject;
        stamps.items = items;
        stamps.card = (RectTransform)inner.parent;
        stamps.card.anchoredPosition = new Vector2(0, -60); // 上に座る猫の耳が切れないように
        stamps.cat = CreateCat(stamps.card, "Cat", 0, new Vector2(0.5f, 1f), new Vector2(0, -8), 340, pet: true);
        stamps.note = CreateText(inner, "Note", StampCard.Welcome, 40, mid, new Vector2(0, 384), new Vector2(610, 60), HudBrown);
        FitText(stamps.note, 26, 40);
        stamps.cells = Enumerable.Range(0, StampCard.Days).Select(i =>
        {
            bool last = i == StampCard.Days - 1;
            Image tile = CreatePuff(inner, $"Day{i + 1}", last ? "TileHoney" : "TileRose", mid, last ? new Vector2(0, -154) : new Vector2((i % 3 - 1) * 206, 246 - i / 3 * 200), new Vector2(last ? 600 : 188, 184));
            CreateText(tile.transform, "Number", $"{i + 1}", 36, mid, new Vector2(last ? -272 : -66, 62), new Vector2(50, 46), HudPink);
            RectTransform content = CreateRect(tile.transform, "Content", mid, Vector2.zero, Vector2.zero);
            if (last)
            {
                for (int k = 0; k < 3; k++) CreateItemIcon(content, (Items.Kind)k, new Vector2(-186 + k * 112, -4), 104);
                CreateText(content, "All", StampCard.All, 36, mid, new Vector2(196, 0), new Vector2(190, 110), HudBrown).textWrappingMode = TextWrappingModes.NoWrap;
            }
            else
            {
                CreateItemIcon(content, StampCard.Rewards[i], new Vector2(4, 0), 104);
                int amount = Items.Amount(StampCard.Rewards[i]);
                if (amount > 1) CreateText(content, "Count", $"×{amount}", 34, mid, new Vector2(56, -58), new Vector2(70, 44), HudBrown);
            }
            Image mark = CreateImage(tile.transform, "Stamp", PanelPath("Stamp"), mid, new Vector2(last ? 196 : 0, 0), Vector2.one * 176, Image.Type.Simple);
            mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, new[] { -12, 8, -5, 14, -9, 5, -12 }[i]);
            return new StampCard.Cell { root = tile.rectTransform, stamp = mark.rectTransform, content = content.gameObject.AddComponent<CanvasGroup>() };
        }).ToArray();
        Image ok = CreateMenuButton(inner, "StampOkButton", "OK", -346, "Pink", labelFont);
        AddButton(ok, stamps.Close);
        stamps.ok = ok.gameObject;
        stamps.paw = CreateImage(veil.transform, "Paw", "Assets/UI/Paw.png", mid, Vector2.zero, new Vector2(400, 1200), Image.Type.Simple).rectTransform;
        stamps.paw.pivot = new Vector2(0.5f, (2f + 0.68f) / 3f); // 肉球の真ん中
        veil.gameObject.SetActive(false);
    }

    // タイトルの左上、「i」の下に置く、チョコの箱のボタン（期間のあいだだけ）
    private static ChocoBox BuildChocoButton(GameObject hud, Transform parent)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var choco = hud.AddComponent<ChocoBox>();
        Image box = CreateImage(parent, "TitleChocoButton", ChocoPath("Closed"), new Vector2(0.5f, 1f), Vector2.zero, Vector2.one * 176, Image.Type.Simple);
        box.rectTransform.pivot = mid;
        choco.button = box.rectTransform;
        Image pill = CreatePuff(box.transform, "Count", "ButtonChoco", mid, new Vector2(0, -80), new Vector2(132, 50));
        choco.count = CreateText(pill.transform, "Text", "12/12", 32, mid, new Vector2(0, 2), new Vector2(122, 46), HudCream);
        choco.count.textWrappingMode = TextWrappingModes.NoWrap;
        choco.mark = CreateNew(box.transform, new Vector2(58, 62));
        AddButton(box, choco.Open);
        return choco;
    }

    private static string ChocoPath(string name) => $"Assets/UI/Choco/{name}.png";
    private static Sprite LoadChoco(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ChocoPath(name));

    // まるい棒のメーター。返すのは、この幅で棒を切り取るわく
    private static RectTransform CreateBar(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        Image track = CreatePuff(parent, name, "ButtonMilk", new Vector2(0.5f, 0.5f), pos, size);
        var left = new Vector2(0f, 0.5f);
        RectTransform mask = CreateRect(track.transform, "Mask", left, Vector2.zero, size + Vector2.up * 20f);
        mask.gameObject.AddComponent<RectMask2D>();
        CreatePuff(mask, "Fill", "ButtonPink", left, Vector2.zero, size);
        return mask;
    }

    // チョコの箱: 左に 3 × 4 の箱、右に 1 段ごとのごほうび。下に、たまるお菓子と、次の 1 粒までのメーター
    private static void BuildChocoBox(GameObject hud, TitleView title, SweetData[] tiers, ItemBar items, StageFlow flow, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        ChocoBox choco = title.choco;
        var (veil, inner, _) = CreatePanel(hud, "ChocoPanel", "Shop", Valentine.Title, new Vector2(860, 1446), scoreFont);
        choco.panel = veil.gameObject;
        choco.items = items;
        choco.shops = title.shops;
        choco.card = (RectTransform)inner.parent;
        choco.card.anchoredPosition = new Vector2(0, -84); // 上に座る猫の耳が切れないように
        choco.cat = CreateCat(choco.card, "Cat", 0, new Vector2(0.5f, 1f), new Vector2(0, -8), 300, pet: true);
        choco.note = CreateText(inner, "Note", Valentine.About, 42, mid, new Vector2(0, 546), new Vector2(690, 108), HudBrown);
        FitText(choco.note, 30, 42);

        const float scale = 0.625f, pitch = 230f * scale; // render_choco.py の PITCH
        Image box = CreateImage(inner, "Box", ChocoPath("Box"), mid, new Vector2(-78, 118), Vector2.zero, Image.Type.Simple);
        box.rectTransform.sizeDelta = box.sprite.rect.size * scale;
        Vector2 Cell(int i) => new((i % Valentine.PerRow - 1) * pitch, ((Valentine.Rows - 1) * 0.5f - i / Valentine.PerRow) * pitch);
        choco.chocos = Enumerable.Range(0, Valentine.Cells).Select(i =>
        {
            Image one = CreateImage(box.transform, $"Choco{i}", ChocoPath($"Choco_{i}"), mid, Cell(i), Vector2.zero, Image.Type.Simple);
            one.rectTransform.sizeDelta = one.sprite.rect.size * scale;
            return one;
        }).ToArray();
        choco.prizes = Enumerable.Range(0, Valentine.Rows).Select(r =>
        {
            var reward = (Valentine.Reward)r;
            Image tile = CreatePuff(inner, $"Prize{r}", "TileHoney", mid, new Vector2(278, box.rectTransform.anchoredPosition.y + Cell(r * Valentine.PerRow).y), new Vector2(148, 136));
            RectTransform content = CreateRect(tile.transform, "Content", mid, Vector2.zero, Vector2.zero);
            if (reward is Valentine.Reward.Rainbow or Valentine.Reward.Paw)
                CreateItemIcon(content, reward == Valentine.Reward.Rainbow ? Items.Kind.Rainbow : Items.Kind.Paw, new Vector2(0, 2), 108);
            else
            {
                bool story = reward == Valentine.Reward.Story;
                CreateImage(content, "Picture", story ? StoryPath($"Story_{Stories.Secret}") : ShopPicture(Shops.All.First(s => s.box)), mid, new Vector2(0, 20), story ? new Vector2(122, 86) : new Vector2(122, 83), Image.Type.Simple);
                CreateText(content, "Name", story ? Stories.Short : Shops.Title, 30, mid, new Vector2(0, -44), new Vector2(130, 42), HudBrown);
            }
            Image check = CreateImage(tile.transform, "Check", PanelPath("Check"), mid, new Vector2(48, -42), Vector2.one * 74, Image.Type.Simple);
            AddButton(tile, choco.Touch, r);
            return new ChocoBox.Prize { root = tile.rectTransform, content = content.gameObject.AddComponent<CanvasGroup>(), check = check.gameObject };
        }).ToArray();

        CreateText(inner, "Works", Valentine.Works, 30, mid, new Vector2(0, -276), new Vector2(600, 44), HudPink);
        for (int i = 0; i < Valentine.Tiers.Length; i++)
        {
            int tier = Valentine.Tiers[i];
            float x = (i - 1.5f) * 164f;
            StageFlow.SetIcon(CreateRaw(inner, $"Sweet{tier}", new Vector2(x - 22, -350), 104), tiers[tier - 1]);
            CreateText(inner, $"Worth{tier}", $"+{Valentine.Worth(tier)}", 34, mid, new Vector2(x + 54, -372), new Vector2(70, 48), HudBrown);
        }
        const float barWidth = 400f;
        CreateImage(inner, "Heart", ChocoPath("Heart"), mid, new Vector2(-284, -440), Vector2.one * 84, Image.Type.Simple);
        choco.gauge = CreateBar(inner, "Bar", new Vector2(-28, -440), new Vector2(barWidth, 44));
        choco.gaugeWidth = barWidth;
        choco.left = CreateText(inner, "Left", "12/20", 40, mid, new Vector2(262, -438), new Vector2(170, 56), HudBrown);
        Image ok = CreatePuff(inner, "ChocoOkButton", "ButtonPink", mid, new Vector2(0, -534), new Vector2(420, 118));
        CreateText(ok.transform, "Label", "OK", 58, mid, new Vector2(0, 4), new Vector2(380, 90), HudCream, labelFont);
        AddButton(ok, choco.Close);
        choco.ok = ok.gameObject;
        veil.gameObject.SetActive(false);

        // 遊んでいる間の札: 「残り」の下に、たまったときだけ出る
        const float pillBar = 116f;
        Image pill = CreatePuff(hud.transform, "ChocoPill", "TileRose", Vector2.one, new Vector2(-142, -640), new Vector2(212, 92));
        pill.rectTransform.pivot = mid;
        pill.transform.SetSiblingIndex(flow.cat.transform.GetSiblingIndex() + 1); // 結果などの画面より後ろ
        choco.pill = pill.rectTransform;
        choco.heart = LoadChoco("Heart");
        choco.pillIcon = CreateImage(pill.transform, "Heart", ChocoPath("Heart"), mid, new Vector2(-62, 2), Vector2.one * 78, Image.Type.Simple);
        choco.pillHeart = choco.pillIcon.rectTransform;
        choco.pillGauge = CreateBar(pill.transform, "Bar", new Vector2(36, 0), new Vector2(pillBar, 34));
        choco.pillWidth = pillBar;
        pill.gameObject.SetActive(false);
    }

    // お店を選ぶ: 写真のカードを 2 列 × 3 段と、チョコの箱で開く特別なお店の横長のカード。下に猫のことばと、あつめた星
    private static void BuildShopPicker(GameObject hud, ShopPicker shops, Material scoreFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var (veil, inner, _) = CreatePanel(hud, "ShopPanel", "Shop", Shops.Title, new Vector2(860, 1446), scoreFont);
        shops.panel = veil.gameObject;
        shops.card = (RectTransform)inner.parent;
        shops.card.anchoredPosition = new Vector2(0, -84); // 上に座る猫の耳が切れないように
        shops.cat = CreateCat(shops.card, "Cat", 0, new Vector2(0.5f, 1f), new Vector2(0, -8), 300, pet: true);
        shops.tileHere = LoadPanel("TileHoney");
        shops.tileOther = LoadPanel("TileRose");
        shops.tagHere = LoadPanel("ButtonCaramel");
        shops.tagGo = LoadPanel("ButtonGreen");
        shops.cards = Shops.All.Select((s, i) =>
        {
            Image tile = CreatePuff(inner, $"Shop{i}", "TileRose", mid, s.box ? new Vector2(0, -345) : new Vector2((i % 2 * 2 - 1) * 186, 434 - i / 2 * 312), s.box ? new Vector2(728, 152) : new Vector2(356, 272));
            Image picture = CreateImage(tile.transform, "Picture", ShopPicture(s), mid, s.box ? new Vector2(-250, 1) : new Vector2(0, 52), s.box ? new Vector2(184, 126) : new Vector2(226, 155), Image.Type.Simple);
            var name = CreateText(tile.transform, "Name", s.name, s.box ? 40 : 33, mid, s.box ? new Vector2(84, 32) : new Vector2(0, -47), new Vector2(s.box ? 420 : 330, 46), HudBrown);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            FitText(name, 26, s.box ? 40 : 33);
            RectTransform locked = CreateRect(tile.transform, "Locked", mid, Vector2.zero, new Vector2(330, 240));
            CreateImage(locked, "Lock", PanelPath("Lock"), mid, picture.rectTransform.anchoredPosition, Vector2.one * (s.box ? 90 : 104), Image.Type.Simple);
            var under = s.box ? new Vector2(84, -30) : new Vector2(0, -98);
            Image pill = CreatePuff(locked, "Pill", "ButtonGray", mid, under, new Vector2(s.box ? 300 : 210, 54));
            TextMeshProUGUI need = null;
            if (s.box)
            {
                CreateImage(pill.transform, "Heart", ChocoPath("Heart"), mid, new Vector2(-108, 2), Vector2.one * 62, Image.Type.Simple);
                CreateText(pill.transform, "Left", Valentine.ShopNeed, 34, mid, new Vector2(24, 2), new Vector2(210, 54), HudCream).textWrappingMode = TextWrappingModes.NoWrap;
            }
            else
            {
                CreateText(pill.transform, "Left", Shops.Left, 34, mid, new Vector2(-62, 2), new Vector2(90, 54), HudCream).textWrappingMode = TextWrappingModes.NoWrap;
                CreateImage(pill.transform, "Star", PanelPath("StarOn"), mid, new Vector2(4, 3), Vector2.one * 48, Image.Type.Simple);
                need = CreateText(pill.transform, "Need", "60", 38, mid, new Vector2(62, 2), new Vector2(80, 54), HudCream);
            }
            Image tag = CreateSmallButton(tile.transform, "Tag", Shops.Here, "Green", under, new Vector2(210, 54), 32, null);
            AddButton(tile, shops.Choose, i);
            return new ShopPicker.Card
            {
                root = tile.rectTransform, art = Picture(tile), picture = picture, locked = locked, tagRoot = tag.gameObject, tag = Picture(tag), tagText = tag.GetComponentInChildren<TextMeshProUGUI>(), need = need,
            };
        }).ToArray();
        shops.note = CreateText(inner, "Note", Shops.Pick, 42, mid, new Vector2(0, -410), new Vector2(700, 112), HudBrown);
        FitText(shops.note, 30, 42);
        RectTransform sum = CreateRect(inner, "Sum", mid, new Vector2(0, -514), Vector2.zero);
        CreateImage(sum, "Star", PanelPath("StarOn"), mid, new Vector2(-44, 2), Vector2.one * 72, Image.Type.Simple);
        shops.total = CreateText(sum, "Total", "60", 56, mid, new Vector2(44, 0), new Vector2(110, 76), HudBrown);
        veil.gameObject.SetActive(false);
    }

    // お話の本だなと、読む画面
    private static void BuildStories(GameObject hud, PartnerPicker picker, PartnerMode partner, Material scoreFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var low = new Vector2(0.5f, 0f);
        string[] tags = { "ButtonPink", "ButtonGreen", "ButtonCaramel" };
        var shelf = hud.GetComponent<StoryShelf>();
        var book = hud.AddComponent<StoryBook>();
        shelf.book = book;
        book.shelf = shelf;
        partner.book = book;
        var back = hud.GetComponent<PauseMenu>();
        back.book = book;
        back.shelf = shelf;

        // 本だな: 猫ごとに縦に 3 話、下に最後のお話
        var (veil, inner, _) = CreatePanel(hud, "StoryShelfPanel", "HowTo", Stories.Short, new Vector2(860, 1500), scoreFont);
        shelf.panel = veil.gameObject;
        shelf.card = (RectTransform)inner.parent;
        shelf.cats = Enumerable.Range(0, Stages.CatNames.Length).Select(i =>
        {
            float x = (i - 1) * 238f;
            CatView cat = CreateCat(inner, $"Cat{i}", i, mid, new Vector2(x, 462), 172, pet: true);
            Image tag = CreatePuff(inner, $"Name{i}", tags[i], mid, new Vector2(x, 442), new Vector2(196, 56));
            CreateText(tag.transform, "Text", Stages.CatNames[i], 32, mid, new Vector2(0, 2), new Vector2(186, 50), HudCream).textWrappingMode = TextWrappingModes.NoWrap;
            return cat;
        }).ToArray();
        shelf.cards = Stories.All.Select((s, i) =>
        {
            bool last = s.cat == Stories.Everyone;
            Image tile = last
                ? CreatePuff(inner, $"Story{i}", "TileHoney", mid, new Vector2(0, -482), new Vector2(StoryShelf.Wide, 188))
                : CreatePuff(inner, $"Story{i}", "TileRose", mid, new Vector2((s.cat - 1) * 238f, 282 - (Stories.Number(i) - 1) * 256), new Vector2(228, 244));
            Vector2 at = last ? new Vector2(-222, 0) : new Vector2(0, 36), size = new Vector2(210, 148) * (last ? 1.08f : 1f);
            Image picture = CreateImage(tile.transform, "Picture", StoryPath($"Story_{i}"), mid, at, size, Image.Type.Simple);
            TextMeshProUGUI name = CreateText(tile.transform, "Name", last ? s.name : s.name.Replace(" ", "\n"), last ? 42 : 29, mid, last ? new Vector2(118, 26) : new Vector2(0, -78), last ? new Vector2(420, 64) : new Vector2(212, 74), HudBrown);
            FitText(name, 20, last ? 42 : 29);
            name.lineSpacing = -18f;
            RectTransform heading = null;
            if (last)
            {
                TextMeshProUGUI sub = CreateText(tile.transform, "Heading", Stories.Heading(i), 30, mid, new Vector2(118, -34), new Vector2(420, 46), HudPink);
                FitText(sub, 20, 30);
                heading = sub.rectTransform;
            }
            RectTransform locked = CreateRect(tile.transform, "Locked", mid, at, size);
            CreateImage(locked, "Lock", PanelPath("Lock"), mid, new Vector2(0, last ? 0 : 20), Vector2.one * 84, Image.Type.Simple);
            var entry = new StoryShelf.Card { root = tile.rectTransform, art = Picture(tile).rectTransform, name = name.rectTransform, heading = heading, picture = picture, locked = locked.gameObject, fresh = CreateNew(tile.transform, last ? new Vector2(306, 86) : new Vector2(76, 108)) };
            if (!last)
            {
                Image pill = CreateSmallButton(locked, "Pill", $"{Stories.Left} 80個", "Gray", new Vector2(0, -46), new Vector2(160, 48), 27, null);
                entry.need = pill.GetComponentInChildren<TextMeshProUGUI>();
            }
            AddButton(tile, shelf.Choose, i);
            return entry;
        }).ToArray();
        shelf.note = CreateText(inner, "Note", Stories.Pick, 34, mid, new Vector2(0, -606), new Vector2(700, 48), HudBrown);
        FitText(shelf.note, 24, 34);
        veil.gameObject.SetActive(false);

        // 読む画面: どこを押しても次へ
        var (cover, page, title) = CreatePanel(hud, "StoryPanel", "Story", Stories.Of(0), new Vector2(860, 1330), scoreFont);
        FitText(title, 40, 76);
        book.panel = cover.gameObject;
        book.card = (RectTransform)page.parent;
        book.title = title;
        Image tap = CreateImage(page, "StoryTap", null, mid, Vector2.zero, new Vector2(768, 1110), Image.Type.Simple);
        tap.color = Color.clear;
        tap.raycastTarget = true;
        var button = tap.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, book.Tap);

        var picSize = new Vector2(712, 600);
        RectTransform window = CreateRect(tap.transform, "Window", mid, new Vector2(0, 232), picSize);
        window.gameObject.AddComponent<RectMask2D>();
        book.picture = CreateRaw(window, "Picture", Vector2.zero, 0);
        book.picture.rectTransform.sizeDelta = picSize;
        // 台所の窓の外からのぞく子猫。窓の形に切り取る（KitchenHeart の絵の窓の場所）
        RectTransform sill = CreateRect(window, "WindowOutside", mid, new Vector2(-12, 191), new Vector2(204, 142));
        sill.gameObject.AddComponent<RectMask2D>();
        book.visitor = CreateCat(sill, "Visitor", 3, new Vector2(0.5f, 0f), Vector2.zero, 190, pet: true);
        book.stage = CreateRect(window, "Stage", low, Vector2.zero, Vector2.zero);
        var soft = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/SoftShadow.png");
        RectTransform Seat(string name)
        {
            RectTransform seat = CreateRect(book.stage, name, low, Vector2.zero, Vector2.zero);
            RawImage shadow = CreateRaw(seat, "Shadow", new Vector2(StoryBook.Base * 0.02f, StoryBook.Base * 0.02f), 0);
            shadow.texture = soft;
            shadow.rectTransform.sizeDelta = new Vector2(StoryBook.Base * 0.88f, StoryBook.Base * 0.24f);
            return seat;
        }
        book.seats = Enumerable.Range(0, 3).Select(i => Seat($"Seat{i}")).ToArray();
        book.cats = book.seats.Select((s, i) => CreateCat(s, "Cat", i, mid, Vector2.zero, StoryBook.Base, pet: true)).ToArray();
        book.propSeat = Seat("PropSeat");
        book.prop = CreateRaw(book.propSeat, "Prop", new Vector2(0, StoryBook.Base * 0.5f), StoryBook.Base);
        book.mouse = AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Mouse"));
        book.choco = AssetDatabase.LoadAssetAtPath<Texture2D>(ChocoPath("Heart"));
        book.box = AssetDatabase.LoadAssetAtPath<Texture2D>(ChocoPath("Closed"));
        book.cocoaTag = LoadPanel("ButtonChoco");
        book.plate = AssetDatabase.LoadAssetAtPath<Texture2D>(StoryPath("Plate"));
        book.shootingStar = CreateImage(book.stage, "ShootingStar", StoryPath("Shooting"), low, Vector2.zero, new Vector2(230, 24), Image.Type.Simple).rectTransform;
        book.shootingStar.pivot = new Vector2(0.05f, 0.5f);
        book.shootingStar.SetAsFirstSibling(); // 猫より後ろ
        book.drops = Enumerable.Range(0, 42).Select(i =>
        {
            Image drop = CreateImage(book.stage, $"Drop{i}", null, low, Vector2.zero, new Vector2(3, 44), Image.Type.Simple);
            float near = 0.7f + i % 7 * 0.08f;
            drop.color = new Color(0.82f, 0.88f, 1f, 0.22f + 0.24f * (near - 0.7f) / 0.48f);
            drop.rectTransform.localScale = new Vector3(near, near, 1f);
            drop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -6.5f);
            return drop.rectTransform;
        }).ToArray();
        book.veil = CreateImage(window, "Veil", null, mid, Vector2.zero, picSize, Image.Type.Simple);
        CreateImage(tap.transform, "Frame", StoryPath("Frame"), mid, new Vector2(0, 232), new Vector2(756, 644), Image.Type.Simple);

        Image caption = CreatePuff(tap.transform, "Caption", "TileHoney", mid, new Vector2(0, -262), new Vector2(712, 292));
        book.caption = Picture(caption);
        book.tellerTile = LoadPanel("TileHoney");
        book.catTile = LoadPanel("TileRose");
        book.text = CreateText(caption.transform, "Text", "", 48, mid, new Vector2(0, -8), new Vector2(664, 236), HudBrown);
        FitText(book.text, 32, 48);
        Image plate = CreatePuff(caption.transform, "Name", tags[0], mid, new Vector2(-210, 146), new Vector2(250, 72));
        book.nameRoot = plate.gameObject;
        book.nameTag = Picture(plate);
        book.nameTags = tags.Select(LoadPanel).ToArray();
        book.nameText = CreateText(plate.transform, "Text", Stages.CatNames[0], 40, mid, new Vector2(0, 3), new Vector2(240, 62), HudCream);
        book.dots = Enumerable.Range(0, Stories.All.Max(s => s.pages.Length)).Select(i =>
            CreateImage(tap.transform, $"Dot{i}", "Assets/UI/Heart.png", mid, new Vector2(0, -478), Vector2.one * 30, Image.Type.Simple)).ToArray();
        book.arrow = CreateImage(tap.transform, "Arrow", StoryPath("Arrow"), mid, new Vector2(316, -474), Vector2.one * 88, Image.Type.Simple).rectTransform;
        cover.gameObject.SetActive(false);
    }

    // 仲良しのハートを横に並べる
    private static Image[] CreateHearts(Transform parent, Vector2 center, float step, float size) => Enumerable.Range(0, PartnerMode.BondHearts)
        .Select(i => CreateImage(parent, $"Heart{i}", PanelPath("HeartOff"), new Vector2(0.5f, 0.5f), center + Vector2.right * ((i - (PartnerMode.BondHearts - 1) * 0.5f) * step), Vector2.one * size, Image.Type.Simple)).ToArray();

    // おたすけハートの札。押すと、使いみちの吹き出しが下に開く
    private static HelpHearts CreateHelp(Transform parent, Vector2 anchor, Vector2 pos)
    {
        var mid = new Vector2(0.5f, 0.5f);
        Image body = CreatePuff(parent, "HelpButton", "Help", anchor, pos, new Vector2(292, 112));
        body.rectTransform.pivot = mid;
        Button button = MakeButton(body);
        var help = body.gameObject.AddComponent<HelpHearts>();
        help.on = LoadPanel("HelpOn");
        help.off = LoadPanel("HelpOff");
        help.hearts = CreateHelpHearts(body.transform, new Vector2(0, -1), 80, 80);
        Image tag = CreatePuff(body.transform, "Tag", "ButtonPink", new Vector2(0.5f, 1f), new Vector2(0, 20), new Vector2(148, 42));
        CreateText(tag.transform, "Text", HelpHearts.Title, 26, mid, new Vector2(0, 2), new Vector2(140, 38), HudCream).textWrappingMode = TextWrappingModes.NoWrap;
        Image bubble = CreatePuff(body.transform, "Bubble", "TileHoney", mid, Vector2.zero, new Vector2(560, 186));
        help.bubble = bubble.rectTransform;
        help.bubble.pivot = Vector2.one;
        help.bubble.anchoredPosition = new Vector2(30, -66); // 右のパネルの × にかからないように
        help.text = CreateText(bubble.transform, "Text", HelpHearts.About, 36, mid, new Vector2(0, 0), new Vector2(520, 160), HudBrown);
        FitText(help.text, 26, 36);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, help.Explain);
        return help;
    }

    private static Image[] CreateHelpHearts(Transform parent, Vector2 center, float step, float size) => Enumerable.Range(0, Encore.PerDay)
        .Select(i => CreateImage(parent, $"Help{i}", PanelPath("HelpOn"), new Vector2(0.5f, 0.5f), center + Vector2.right * ((i - (Encore.PerDay - 1) * 0.5f) * step), Vector2.one * size, Image.Type.Simple)).ToArray();

    // 途中で文字が変わるボタン。長いことばは縮めて入れる
    private static TextMeshProUGUI ButtonLabel(Image button)
    {
        var label = button.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        FitText(label, 36, 62);
        return label;
    }

    // お菓子図鑑: セットごとに、育つ順の 11 種類と、虹色マカロン（ほかのセットでは、おまけ）。中身は開くたびに Zukan が書き込む
    private static void BuildZukan(GameObject hud, Zukan zukan, SweetData[] tiers, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var (veil, inner, _) = CreatePanel(hud, "ZukanPanel", "Zukan", Zukan.Title, new Vector2(860, 1600), scoreFont);
        zukan.panel = veil.gameObject;
        zukan.card = (RectTransform)inner.parent;
        zukan.silhouette = LoadSilhouette();
        zukan.basic = tiers;
        zukan.tabOn = LoadPanel("ButtonPink");
        zukan.tabOff = LoadPanel("ButtonCaramel");
        zukan.tabs = SweetSets.All.Select((s, i) =>
        {
            Image tab = CreateSmallButton(inner, $"ZukanTab{i}", s.tab, "Caramel", new Vector2((i - (SweetSets.All.Length - 1) * 0.5f) * 262, 624), new Vector2(246, 92), 44, labelFont);
            AddButton(tab, zukan.ShowSet, i);
            return new Zukan.Tab { art = Picture(tab), fresh = CreateNew(tab.transform, new Vector2(92, 38)) };
        }).ToArray();
        zukan.count = CreateText(inner, "Count", "", 42, mid, new Vector2(0, 540), new Vector2(680, 56), HudBrown);
        FitText(zukan.count, 26, 42);
        zukan.cells = new Zukan.Cell[12];
        for (int i = 0; i < zukan.cells.Length; i++)
        {
            bool rainbow = i == zukan.cells.Length - 1;
            Image tile = CreatePuff(inner, $"Zukan{i + 1}", rainbow ? "TileHoney" : "TileRose", mid, new Vector2((i % 3 - 1) * 236, 386 - i / 3 * 246), new Vector2(216, 234));
            var cell = new Zukan.Cell { root = tile.rectTransform, icon = CreateRaw(tile.transform, "Icon", new Vector2(0, 28), 138) };
            if (!rainbow) CreateText(tile.transform, "Number", $"{i + 1}", 30, mid, new Vector2(-81, 90), new Vector2(50, 40), HudPink);
            cell.label = CreateText(tile.transform, "Name", "", 28, mid, new Vector2(0, -74), new Vector2(204, 76), HudBrown);
            FitText(cell.label, 20, 28);
            cell.label.lineSpacing = -24f;
            cell.fresh = CreateNew(tile.transform, new Vector2(70, 102));
            zukan.cells[i] = cell;
        }
        for (int i = 0; i < 10; i++) // となりへ育つ矢印。段の終わりは、番号でつながりがわかる
            if (i % 3 < 2) CreateText(inner, $"Arrow{i}", "→", 40, mid, new Vector2((i % 3 - 0.5f) * 236, 414 - i / 3 * 246), new Vector2(60, 60), HudPink);
        AddButton(CreateMenuButton(inner, "ZukanOkButton", "OK", -592, "Pink", labelFont), zukan.Close);
        veil.gameObject.SetActive(false);
    }

    // はじめてのお菓子を作ったときのお知らせ。遊ぶ手をじゃましないよう、触っても反応しない
    private static void BuildZukanToast(GameObject hud, Zukan zukan, Tutorial tutorial, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        zukan.tutorial = tutorial;
        Image toast = CreatePuff(hud.transform, "ZukanToast", "TileHoney", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(470, 138));
        toast.transform.SetSiblingIndex(tutorial.bubble.GetSiblingIndex()); // ポーズや結果の画面より後ろ
        toast.rectTransform.pivot = mid;
        toast.rectTransform.anchoredPosition = new Vector2(0, -470);
        zukan.toast = toast.rectTransform;
        zukan.toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        zukan.toastGroup.blocksRaycasts = false;
        zukan.toastIcon = CreateRaw(toast.transform, "Icon", new Vector2(-160, 2), 124);
        CreateText(toast.transform, "New", Zukan.New, 30, mid, new Vector2(66, 30), new Vector2(310, 44), HudPink);
        zukan.toastName = CreateText(toast.transform, "Name", "", 42, mid, new Vector2(66, -22), new Vector2(310, 60), HudBrown);
        FitText(zukan.toastName, 24, 42);
        toast.gameObject.SetActive(false);
    }

    private static Material LoadSilhouette()
    {
        const string path = "Assets/Materials/UISilhouette.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        System.IO.Directory.CreateDirectory("Assets/Materials");
        mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/UISilhouette.shader"));
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // 「NEW」の小さな札
    private static GameObject CreateNew(Transform parent, Vector2 pos) =>
        CreateSmallButton(parent, "New", "NEW", "Pink", pos, new Vector2(84, 42), 24, null).gameObject;

    private static Image CreateSmallButton(Transform parent, string name, string label, string color, Vector2 pos, Vector2 size, float fontSize, Material font)
    {
        var mid = new Vector2(0.5f, 0.5f);
        Image image = CreatePuff(parent, name, "Button" + color, mid, pos, size);
        CreateText(image.transform, "Label", label, fontSize, mid, new Vector2(0, size.y * 0.04f), size - new Vector2(16, 8), HudCream, font).textWrappingMode = TextWrappingModes.NoWrap;
        return image;
    }

    // ステージ 1 のお手本: 注文カードの下に猫のことば、手元に肉球
    private static Tutorial BuildTutorial(GameObject hud, StageFlow flow)
    {
        var tutorial = hud.AddComponent<Tutorial>();
        tutorial.input = UnityEngine.Object.FindFirstObjectByType<InputHandler>();
        Image bubble = CreatePuff(hud.transform, "TutorialBubble", "TileRose", new Vector2(0.5f, 1f), new Vector2(26, -262), new Vector2(412, 208));
        bubble.transform.SetSiblingIndex(flow.cat.transform.GetSiblingIndex() + 1); // ポーズや結果の画面より後ろ
        bubble.rectTransform.pivot = new Vector2(0f, 0.5f); // 猫のほうから、ふくらんで出る
        bubble.rectTransform.anchoredPosition = new Vector2(26 - 206, -262 - 104);
        CreateImage(bubble.transform, "Tail", PanelPath("WishTail"), new Vector2(0f, 0.5f), new Vector2(-62, -6), new Vector2(76, 66), Image.Type.Simple);
        tutorial.bubble = bubble.rectTransform;
        tutorial.text = CreateText(bubble.transform, "Text", Tutorial.Same, 40, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(372, 176), HudBrown);
        FitText(tutorial.text, 26, 41);

        GameObject palm = CreatePalm(hud.transform, Vector2.zero, 180);
        palm.transform.SetSiblingIndex(flow.cat.transform.GetSiblingIndex() + 2);
        tutorial.palm = (RectTransform)palm.transform;
        tutorial.palmGroup = palm.AddComponent<CanvasGroup>();
        tutorial.palmGroup.blocksRaycasts = false;
        bubble.gameObject.SetActive(false);
        palm.SetActive(false);
        return tutorial;
    }

    // 音楽・効果音・振動の入り切り。ポーズ画面とステージ選択（音だけ）に置く
    private static void CreateSoundToggle(Transform parent, string name, SoundToggle.Kind kind, Vector2 anchor, Vector2 pos, float size)
    {
        string art = kind switch { SoundToggle.Kind.Music => "Music", SoundToggle.Kind.Effects => "Sound", _ => "Vibration" };
        Image image = CreateImage(parent, name, PanelPath(art + "On"), anchor, pos, Vector2.one * size, Image.Type.Simple);
        var toggle = image.gameObject.AddComponent<SoundToggle>();
        toggle.kind = kind;
        toggle.on = image.sprite;
        toggle.off = LoadPanel(art + "Off");
        AddButton(image, toggle.Toggle);
    }

    // 暗幕の上に、大きなカードを出す。art = generate_panels.py の CARDS の名前
    private static (Image veil, RectTransform inner, TextMeshProUGUI title) CreatePanel(GameObject hud, string name, string art, string title, Vector2 size, Material font)
    {
        var center = new Vector2(0.5f, 0.5f);
        Image veil = CreateImage(hud.transform, name, null, center, Vector2.zero, Vector2.zero, Image.Type.Simple);
        veil.color = new Color(0.36f, 0.17f, 0.15f, 0.55f);
        veil.raycastTarget = true;
        veil.rectTransform.anchorMin = Vector2.zero;
        veil.rectTransform.anchorMax = Vector2.one;

        Image card = CreatePuff(veil.transform, "Card", art, center, Vector2.zero, size);
        var text = CreateText(card.transform, "Title", title, 100, new Vector2(0.5f, 1f), new Vector2(0, -42), new Vector2(size.x - 250, 126), HudCream, font);
        FitText(text, 50, 100);
        RectTransform inner = CreateRect(card.transform, "Inner", new Vector2(0.5f, 0f), new Vector2(0, 44), new Vector2(size.x - 92, size.y - 220));
        // 右上の角の ×。「戻る」と同じで、いちばん手前のパネルを閉じて 1 つ前へ戻る
        Image close = CreateImage(card.transform, name.Replace("Panel", "Close"), PanelPath("Close"), Vector2.one, new Vector2(12, 6), Vector2.one * 124, Image.Type.Simple);
        AddButton(close, hud.GetComponent<PauseMenu>().Back);
        return (veil, inner, text);
    }

    // ---- generate_panels.py の絵 ----
    private const float PanelScale = 1.2f, PanelPad = 24f; // 生成スクリプトの SCALE と PAD
    private const float ButtonBorder = 108f, TileBorder = 90f; // 伸ばさない端の幅（画素）
    private const float ButtonHeight = 140f; // 描いたときの高さ
    private static TMP_FontAsset hudFont;
    private static Material creamFont;

    private static string PanelPath(string art) => $"Assets/UI/Panels/{art}.png";
    private static Sprite LoadPanel(string art) => AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath(art));

    // ぷっくりした絵を貼る。絵には影の余白があるので、ひとまわり大きく描き、当たり判定と配置は見た目の大きさ（size）のままにする
    private static Image CreatePuff(Transform parent, string name, string art, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image body = CreateImage(parent, name, null, anchor, pos, size, Image.Type.Simple);
        body.color = Color.clear;
        body.canvasRenderer.cullTransparentMesh = true;
        bool button = art.StartsWith("Button"), sliced = button || art.StartsWith("Tile");
        float shrink = button ? ButtonHeight / size.y : 1f; // 小さなボタンは、角の丸みごと縮める
        Image picture = CreateImage(body.transform, "Art", PanelPath(art), new Vector2(0.5f, 0.5f), Vector2.zero, size + Vector2.one * (PanelPad * 2f / shrink), sliced ? Image.Type.Sliced : Image.Type.Simple);
        picture.pixelsPerUnitMultiplier = shrink;
        if (!sliced)
        {
            Vector2 drawn = picture.sprite.rect.size / PanelScale - Vector2.one * (PanelPad * 2f);
            if ((drawn - size).magnitude > 2f) Debug.LogError($"[Phase1] {name} の大きさ {size} と、絵 {art} の大きさ {drawn} が違います。generate_panels.py の CARDS を直してください");
        }
        return body;
    }

    private static Image Picture(Image puff) => puff.transform.Find("Art").GetComponent<Image>();

    private static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    // お客さんの猫。pos は足元の位置、size は絵のマスの大きさ（猫はその 8 割ほど）
    // pet = なでられる（大きな猫がいる画面だけ。遊んでいる間の猫は、投げる指のじゃまになるので付けない）
    private static CatView CreateCat(Transform parent, string name, int coat, Vector2 anchor, Vector2 pos, float size, bool pet = false)
    {
        var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        root.anchorMin = root.anchorMax = anchor;
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = pos;
        root.sizeDelta = Vector2.one * size;
        var art = CreateRaw(root, "Art", Vector2.zero, size);
        art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        art.rectTransform.pivot = new Vector2(0.5f, 0.05f); // 足元を軸に伸び縮みする
        art.rectTransform.anchoredPosition = Vector2.zero;
        var cat = root.gameObject.AddComponent<CatView>();
        cat.art = art;
        cat.coats = CatNames.Select(CatPath).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).ToArray();
        cat.coat = coat;
        art.texture = cat.coats[coat];
        art.uvRect = new Rect(0f, 0.5f, 1f / 3f, 0.5f);
        if (pet)
        {
            art.raycastTarget = true;
            art.raycastPadding = new Vector4(size * 0.10f, size * 0.04f, size * 0.10f, size * 0.06f); // 絵のまわりの余白
            root.gameObject.AddComponent<CatPet>();
        }
        return cat;
    }

    // 上の中央: 注文カード（左下の猫の吹き出し）。右の NEXT の下: 残りの投げる数
    private static void BuildOrderHud(GameObject hud, StageFlow flow, Material labelFont)
    {
        var top = new Vector2(0.5f, 1f);
        var mid = new Vector2(0.5f, 0.5f);
        Image card = CreatePuff(hud.transform, "OrderCard", "Order", top, new Vector2(-32, -35), new Vector2(520, 210));
        flow.orderCard = card.gameObject;
        flow.cat = CreateCat(hud.transform, "Cat", 0, new Vector2(0f, 1f), new Vector2(142, -478), 290);
        flow.finaleCats = Enumerable.Range(0, 3).Select(i => CreateCat(hud.transform, $"FinaleCat{i}", i, new Vector2(0.5f, 0.5f), Vector2.zero, i == 1 ? 330 : 290)).ToArray();
        CreateImage(card.transform, "Tail", PanelPath("BubbleTail"), new Vector2(0f, 0f), new Vector2(-6, -84), new Vector2(96, 106), Image.Type.Simple);
        flow.orderTitle = CreateText(card.transform, "Title", Words.Stage(1), 34, top, new Vector2(0, -15), new Vector2(460, 48), HudCream, labelFont);
        RectTransform inner = CreateRect(card.transform, "Inner", top, new Vector2(0, -62), new Vector2(478, 130));
        flow.slots = Enumerable.Range(0, 2).Select(i =>
        {
            var root = new GameObject($"Order{i}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(inner, false);
            root.sizeDelta = new Vector2(240, 130);
            RawImage icon = CreateRaw(root, "Icon", new Vector2(-52, 0), 122);
            var count = CreateText(root, "Count", "×1", 66, mid, new Vector2(58, 0), new Vector2(120, 90), HudBrown, labelFont);
            Image check = CreateImage(root, "Check", PanelPath("Check"), mid, new Vector2(56, 0), new Vector2(76, 76), Image.Type.Simple);
            return new StageFlow.Slot { root = root, icon = icon, count = count, check = check.gameObject };
        }).ToArray();

        Image throws = CreatePuff(hud.transform, "ThrowsCard", "Throws", Vector2.one, new Vector2(-45, -342), new Vector2(200, 212));
        flow.throwsCard = throws.gameObject;
        CreateText(throws.transform, "Label", Words.Throws, 30, top, new Vector2(0, -15), new Vector2(166, 42), HudCream, labelFont);
        RectTransform throwsInner = CreateRect(throws.transform, "Inner", top, new Vector2(0, -56), new Vector2(162, 138));
        flow.throwsText = CreateText(throwsInner, "Count", "12", 74, mid, new Vector2(0, 24), new Vector2(152, 90), HudBrown, labelFont);
        FitText(flow.throwsText, 40, 74); // タイムアタックでは「3:00」
        flow.liveStars = Enumerable.Range(0, 3)
            .Select(i => CreateImage(throwsInner, $"Star{i}", PanelPath("StarOn"), mid, new Vector2((i - 1) * 47, -38), Vector2.one * 50, Image.Type.Simple)).ToArray();
    }

    private static void BuildResultPanel(GameObject hud, StageFlow flow, PartnerMode partner, Material scoreFont, Material labelFont)
    {
        var (veil, inner, title) = CreatePanel(hud, "ResultPanel", "Result", Words.Clear, new Vector2(760, 1300), scoreFont);
        flow.resultPanel = veil.gameObject;
        flow.resultCard = (RectTransform)inner.parent;
        flow.resultCard.anchoredPosition = new Vector2(0, -30); // 上に座る猫の耳が切れないように
        Image rays = CreateImage(veil.transform, "Rays", "Assets/UI/Rays.png", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 2000, Image.Type.Simple);
        rays.color = new Color(1f, 0.90f, 0.58f, 0.5f);
        rays.transform.SetAsFirstSibling(); // カードの後ろ
        flow.resultRays = rays.rectTransform;
        flow.resultTitle = title;
        flow.starOn = LoadPanel("StarOn");
        flow.starOff = LoadPanel("StarOff");
        var mid = new Vector2(0.5f, 0.5f);
        flow.resultStars = Enumerable.Range(0, 3)
            .Select(i => CreateImage(inner, $"Star{i}", PanelPath("StarOff"), mid, new Vector2((i - 1) * 195, i == 1 ? 430 : 405), Vector2.one * 185, Image.Type.Simple)).ToArray();
        flow.resultCats = Enumerable.Range(0, 3)
            .Select(i => CreateCat(flow.resultCard, $"Cat{i}", i, new Vector2(0.5f, 1f), new Vector2((i - 1) * 235, i == 1 ? -8 : -12), i == 1 ? 350 : 290, pet: true)).ToArray();
        flow.resultInfo = CreateText(inner, "Info", "12投でクリア！", 50, mid, new Vector2(0, 160), new Vector2(640, 150), HudBrown, labelFont);
        flow.resultScore = CreateText(inner, "Score", "12,345", 124, mid, new Vector2(0, 410), new Vector2(640, 150), HudCream, scoreFont);
        flow.resultScore.enableAutoSizing = true;
        flow.resultScore.fontSizeMin = 70;
        flow.resultScore.fontSizeMax = 124;
        flow.resultScore.textWrappingMode = TextWrappingModes.NoWrap;
        Image box = CreatePuff(inner, "Box", "TileRose", mid, new Vector2(0, 24), new Vector2(604, 344));
        flow.resultBox = box.gameObject;
        flow.resultBoxTitle = CreateText(box.transform, "Title", "いちばん大きなお菓子", 40, mid, new Vector2(0, 122), new Vector2(560, 60), HudBrown);
        flow.resultSlots = Enumerable.Range(0, 2).Select(i =>
        {
            var root = new GameObject($"Slot{i}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(box.transform, false);
            root.sizeDelta = new Vector2(280, 190);
            return new StageFlow.Slot { root = root, icon = CreateRaw(root, "Icon", Vector2.zero, 186), count = CreateText(root, "Count", "×1", 76, mid, new Vector2(88, 0), new Vector2(140, 100), HudBrown, labelFont) };
        }).ToArray();
        flow.resultBoxName = CreateText(box.transform, "Name", "グランドいちごケーキ", 42, mid, new Vector2(0, -124), new Vector2(556, 60), HudBrown);
        FitText(flow.resultBoxName, 28, 42);
        flow.nextButton = CreateMenuButton(inner, "NextStageButton", Words.NextStage, -78, "Pink", labelFont).gameObject;
        AddButton(flow.nextButton.GetComponent<Image>(), flow.NextStage);
        AddButton(CreateMenuButton(inner, "ResultRetryButton", Words.Retry, -234, "Green", labelFont), flow.Retry);
        Image stages = CreateMenuButton(inner, "ResultStagesButton", Words.ToStages, -390, "Caramel", labelFont);
        AddButton(stages, flow.ToSelect);
        flow.resultMenuLabel = ButtonLabel(stages);
        partner.resultHearts = CreateHearts(box.transform, new Vector2(0, 12), 104, 98);
        veil.gameObject.SetActive(false);
    }

    // 始める前に、届けるお菓子と星の条件を見せる
    private static void BuildIntroPanel(GameObject hud, StageFlow flow, Material scoreFont, Material labelFont)
    {
        var (veil, inner, title) = CreatePanel(hud, "IntroPanel", "Intro", Words.Stage(1), new Vector2(760, 1400), scoreFont);
        flow.introPanel = veil.gameObject;
        flow.introCard = (RectTransform)inner.parent;
        flow.introTitle = title;
        var mid = new Vector2(0.5f, 0.5f);
        // 猫と、その吹き出し
        flow.introCat = CreateCat(inner, "Cat", 0, mid, new Vector2(-196, 296), 310, pet: true);
        CreateImage(inner, "WishTail", PanelPath("WishTail"), mid, new Vector2(-76, 398), new Vector2(76, 66), Image.Type.Simple);
        Image wish = CreatePuff(inner, "Wish", "TileRose", mid, new Vector2(128, 420), new Vector2(352, 216));
        flow.introWish = CreateText(wish.transform, "Text", "シュークリームが\n食べたいにゃ！", 46, mid, new Vector2(0, -11), new Vector2(330, 180), HudBrown);
        FitText(flow.introWish, 28, 41);
        // 猫の名札
        Image tag = CreatePuff(wish.transform, "Name", "ButtonPink", new Vector2(0.5f, 1f), new Vector2(0, 34), new Vector2(226, 62));
        flow.introName = Picture(tag);
        flow.nameTags = new[] { "ButtonPink", "ButtonGreen", "ButtonCaramel" }.Select(LoadPanel).ToArray();
        var nameText = CreateText(tag.transform, "Text", Stages.CatNames[0], 36, mid, new Vector2(0, 3), new Vector2(220, 56), HudCream);
        flow.introNameText = nameText;
        flow.introSlots = Enumerable.Range(0, 2).Select(i =>
        {
            var root = new GameObject($"Order{i}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(inner, false);
            root.anchoredPosition = new Vector2(0, 205);
            root.sizeDelta = new Vector2(280, 200);
            var count = CreateText(root, "Count", "×1", 76, mid, new Vector2(88, 0), new Vector2(140, 100), HudBrown, labelFont);
            return new StageFlow.Slot { root = root, icon = CreateRaw(root, "Icon", new Vector2(-50, 0), 188), count = count };
        }).ToArray();

        Image rules = CreatePuff(inner, "Rules", "TileRose", mid, new Vector2(0, -82), new Vector2(604, 384));
        flow.introNote = CreateText(rules.transform, "RuleLabel", "少ない数でクリアすると星アップ！", 36, mid, new Vector2(0, 144), new Vector2(556, 60), HudBrown);
        FitText(flow.introNote, 24, 36);
        flow.introRules = Enumerable.Range(0, 3).Select(row =>
        {
            float y = 70 - row * 92;
            for (int s = 0; s < 3; s++)
                CreateImage(rules.transform, $"Star{row}{s}", PanelPath(s < 3 - row ? "StarOn" : "StarOff"), mid, new Vector2(-205 + s * 76, y), Vector2.one * 78, Image.Type.Simple);
            return CreateText(rules.transform, $"Rule{row}", "38投以内", 54, mid, new Vector2(140, y), new Vector2(300, 80), HudBrown);
        }).ToArray();
        AddButton(CreateMenuButton(inner, "StartButton", Words.Start, -478, "Pink", labelFont), flow.StartStage);
        flow.introHint = CreateText(inner, "Hint", Stages.TipText(Stages.Tip.Swap), 40, mid, new Vector2(0, -335), new Vector2(620, 70), HudBrown);
        FitText(flow.introHint, 26, 40);
        flow.introTip = CreateRaw(inner, "Tip", new Vector2(-262, -334), 118);
        Texture2D box = AssetDatabase.LoadAssetAtPath<Texture2D>(BoxPath(6)), mouse = AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Mouse"));
        flow.tipPictures = new[] { null, box, box, AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Pudding")), mouse, mouse, null, AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Bee")), AssetDatabase.LoadAssetAtPath<Texture2D>(SweetSpritePath("Penguin")) };
        veil.gameObject.SetActive(false);
    }

    // 星のメーター: 星 5 つと、その先のプレゼント
    private static StarGauge CreateGauge(Transform parent, Vector2 pos)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var root = new GameObject("Gauge", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        root.anchoredPosition = pos;
        root.sizeDelta = new Vector2(480, 130);
        var gauge = root.gameObject.AddComponent<StarGauge>();
        gauge.stars = Enumerable.Range(0, Items.StarsPerGift)
            .Select(i => CreateImage(root, $"Star{i}", PanelPath("StarOff"), mid, new Vector2(-200 + i * 68, 22), Vector2.one * 66, Image.Type.Simple)).ToArray();
        gauge.gift = CreateImage(root, "Gift", "Assets/UI/Gift.png", mid, new Vector2(182, 4), Vector2.one * 124, Image.Type.Simple).rectTransform;
        gauge.label = CreateText(root, "Label", "あと5つでプレゼント！", 32, mid, new Vector2(-64, -40), new Vector2(360, 50), HudBrown);
        gauge.on = LoadPanel("StarOn");
        gauge.off = LoadPanel("StarOff");
        return gauge;
    }

    private static GameObject CreatePalm(Transform parent, Vector2 pos, float size) =>
        CreateImage(parent, "Palm", PanelPath("Palm"), new Vector2(0.5f, 0.5f), pos, Vector2.one * size, Image.Type.Simple).gameObject;

    // アイテムの絵。kind = Items.Kind
    private static GameObject CreateItemIcon(Transform parent, Items.Kind kind, Vector2 pos, float size)
    {
        var mid = new Vector2(0.5f, 0.5f);
        if (kind == Items.Kind.Rainbow)
        {
            RawImage icon = CreateRaw(parent, "Icon", pos, size);
            StageFlow.SetIcon(icon, LoadRainbow());
            return icon.gameObject;
        }
        if (kind == Items.Kind.Paw)
        {
            Image pink = CreatePuff(parent, "Icon", "ButtonPink", mid, pos, Vector2.one * (size * 0.88f));
            CreatePalm(pink.transform, Vector2.up * (size * 0.03f), size * 0.74f);
            return pink.gameObject;
        }
        Image disc = CreatePuff(parent, "Icon", "ButtonGreen", mid, pos, Vector2.one * (size * 0.88f));
        CreateImage(disc.transform, "Arrows", "Assets/UI/Swap.png", mid, Vector2.zero, Vector2.one * (size * 0.66f), Image.Type.Simple).color = HudCream;
        return disc.gameObject;
    }

    // 猫の下のアイテムボタン、星のメーター、プレゼントを開ける画面
    private static ItemBar BuildItems(GameObject hud, StageFlow flow, SweetSpawner spawner, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var bar = hud.AddComponent<ItemBar>();
        flow.items = bar;
        bar.spawner = spawner;
        bar.rainbow = LoadRainbow();

        ItemBar.Slot Button(string name, Items.Kind kind, float y, UnityEngine.Events.UnityAction use)
        {
            Image frame = CreatePuff(hud.transform, name, "Item", new Vector2(0f, 1f), new Vector2(22, y), new Vector2(136, 136));
            frame.transform.SetSiblingIndex(flow.cat.transform.GetSiblingIndex() + 1); // 説明や結果の画面より後ろ
            CreateItemIcon(frame.transform, kind, Vector2.zero, 98);
            Image badge = CreatePuff(frame.transform, "Badge", "ButtonGreen", new Vector2(1f, 0f), new Vector2(18, -14), new Vector2(86, 52));
            var count = CreateText(badge.transform, "Count", "×1", 36, mid, new Vector2(0, 1), new Vector2(84, 50), HudCream, labelFont);
            AddButton(frame, use);
            return new ItemBar.Slot { kind = kind, root = frame.gameObject, count = count };
        }
        bar.buttons = new[] { Button("RainbowButton", Items.Kind.Rainbow, -506, bar.UseRainbow), Button("PawButton", Items.Kind.Paw, -668, bar.UsePaw) };

        // ステージ選択の下: メーターと、持っているアイテム
        Image strip = CreatePuff(flow.selectPanel.transform, "GaugeCard", "Strip", mid, new Vector2(0, -860), new Vector2(900, 178));
        RectTransform stripInner = CreateRect(strip.transform, "Inner", mid, Vector2.zero, new Vector2(856, 138));
        flow.selectGauge = CreateGauge(stripInner, new Vector2(-170, 0));
        bar.owned = new[] { Items.Kind.Rainbow, Items.Kind.Paw, Items.Kind.Swap }.Select((kind, i) =>
        {
            GameObject icon = CreateItemIcon(stripInner, kind, new Vector2(146 + i * 116, 18), 88);
            var count = CreateText(stripInner, $"Owned{i}", "×0", 36, mid, new Vector2(146 + i * 116, -46), new Vector2(110, 46), HudBrown, labelFont);
            return new ItemBar.Slot { kind = kind, root = icon, count = count };
        }).ToArray();
        flow.resultGauge = CreateGauge(flow.resultInfo.transform.parent, new Vector2(0, 92));

        // プレゼント
        var (veil, inner, _) = CreatePanel(hud, "GiftPanel", "Gift", Words.Present, new Vector2(760, 1120), scoreFont);
        bar.giftPanel = veil.gameObject;
        veil.color = new Color(0.29f, 0.16f, 0.09f, 0.86f); // 後ろの結果画面と猫が重なって見えないように、濃くする
        bar.giftCard = (RectTransform)inner.parent;
        bar.giftCard.anchoredPosition = new Vector2(0, -60);
        bar.giftCat = CreateCat(bar.giftCard, "Cat", 0, new Vector2(0.5f, 1f), new Vector2(0, -8), 340, pet: true);
        Image rays = CreateImage(inner, "Rays", "Assets/UI/Rays.png", mid, new Vector2(0, 205), Vector2.one * 470, Image.Type.Simple);
        rays.color = new Color(1f, 0.84f, 0.45f, 0.75f);
        bar.giftRays = rays.rectTransform;
        bar.giftBox = CreateImage(inner, "Box", "Assets/UI/Gift.png", mid, new Vector2(0, 205), Vector2.one * 330, Image.Type.Simple).rectTransform;
        bar.giftPicture = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
        bar.giftPicture.SetParent(inner, false);
        bar.giftPicture.anchoredPosition = new Vector2(0, 205);
        bar.giftIcons = new[] { Items.Kind.Rainbow, Items.Kind.Paw, Items.Kind.Swap }.Select(kind => CreateItemIcon(bar.giftPicture, kind, Vector2.zero, 290)).ToArray();
        bar.giftName = CreateText(inner, "Name", Items.Info[0].name, 60, mid, new Vector2(0, -52), new Vector2(630, 90), HudBrown);
        FitText(bar.giftName, 36, 60);
        bar.giftText = CreateText(inner, "Text", Items.Info[0].text, 42, mid, new Vector2(0, -168), new Vector2(620, 130), HudBrown);
        FitText(bar.giftText, 28, 42);
        Image ok = CreateMenuButton(inner, "GiftOkButton", "OK", -334, "Pink", labelFont);
        AddButton(ok, bar.GiftOk);
        bar.giftOk = ok.gameObject;
        bar.giftClose = bar.giftCard.Find("GiftClose").gameObject;
        veil.gameObject.SetActive(false);
        return bar;
    }

    // 失敗したときの「もうちょっと！」: 足りない注文と、続けるボタン
    private static void BuildEncore(GameObject hud, StageFlow flow, SweetSpawner spawner, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var (veil, inner, title) = CreatePanel(hud, "EncorePanel", "Gift", Encore.Almost, new Vector2(760, 1120), scoreFont);
        var encore = hud.AddComponent<Encore>();
        flow.encore = encore;
        encore.flow = flow;
        encore.spawner = spawner;
        encore.panel = veil.gameObject;
        encore.title = title;
        encore.card = (RectTransform)inner.parent;
        encore.card.anchoredPosition = new Vector2(0, -60);
        encore.cat = CreateCat(encore.card, "Cat", 0, new Vector2(0.5f, 1f), new Vector2(0, -8), 340, pet: true);
        encore.ask = CreateText(inner, "Ask", Encore.AskTidy, 50, mid, new Vector2(0, 352), new Vector2(620, 140), HudBrown);
        FitText(encore.ask, 34, 50);
        Image box = CreatePuff(inner, "Box", "TileRose", mid, new Vector2(0, 124), new Vector2(604, 290));
        encore.boxTitle = CreateText(box.transform, "Title", Encore.Missing, 38, mid, new Vector2(0, 100), new Vector2(560, 56), HudBrown);
        encore.served = CreateText(box.transform, "Served", "12個", 112, mid, new Vector2(0, 4), new Vector2(560, 130), HudCream, scoreFont);
        encore.note = CreateText(box.transform, "Note", string.Format(Encore.ToRecord, 3), 38, mid, new Vector2(0, -96), new Vector2(560, 56), HudPink);
        FitText(encore.note, 28, 38);
        encore.slots = Enumerable.Range(0, 2).Select(i =>
        {
            RectTransform root = CreateRect(box.transform, $"Slot{i}", mid, new Vector2(0, -28), new Vector2(280, 180));
            return new StageFlow.Slot { root = root, icon = CreateRaw(root, "Icon", new Vector2(-50, 0), 176), count = CreateText(root, "Count", "×1", 72, mid, new Vector2(88, 0), new Vector2(140, 100), HudBrown, labelFont) };
        }).ToArray();
        Image free = CreateMenuButton(inner, "EncoreButton", Words.Resume, -126, "Pink", labelFont);
        AddButton(free, encore.Accept);
        encore.freeButton = free.gameObject;
        Image movie = CreatePuff(inner, "EncoreAdButton", "ButtonBlue", mid, new Vector2(0, -126), new Vector2(612, 140));
        CreateImage(movie.transform, "Icon", PanelPath("Movie"), mid, new Vector2(-232, 6), new Vector2(112, 112), Image.Type.Simple);
        encore.adLabel = CreateText(movie.transform, "Label", Encore.AdButton, 50, mid, new Vector2(52, 5), new Vector2(446, 100), HudCream, labelFont);
        FitText(encore.adLabel, 34, 50);
        AddButton(movie, encore.Watch);
        var watch = movie.GetComponent<Button>();
        ColorBlock tint = watch.colors;
        tint.disabledColor = Color.white; // 準備中のうすさは adFade だけで決める
        watch.colors = tint;
        encore.adButton = movie.gameObject;
        encore.adFade = movie.gameObject.AddComponent<CanvasGroup>();
        encore.heartOn = LoadPanel("HelpOn");
        encore.heartOff = LoadPanel("HelpOff");
        encore.hearts = CreateHelpHearts(inner, new Vector2(-206, -228), 66, 66);
        encore.left = CreateText(inner, "Left", Encore.UseOne, 36, mid, new Vector2(108, -228), new Vector2(384, 50), HudPink);
        FitText(encore.left, 26, 36);
        AddButton(CreateMenuButton(inner, "EncoreEndButton", Words.Finish, -336, "Caramel", labelFont), encore.Decline);
        veil.gameObject.SetActive(false);
    }

    // 枠に入る大きさまで縮める。改行は文のほうで決める
    private static void FitText(TextMeshProUGUI text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
        text.textWrappingMode = TextWrappingModes.NoWrap;
    }

    // 親いっぱいに広がる層
    private static RectTransform Layer(Transform parent, string name)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    // 演出の層。HUD のいちばん手前に置き、操作のじゃまをしない
    private static void BuildUiFx(GameObject hud, StageFlow flow, Material scoreFont)
    {
        RectTransform root = Layer(hud.transform, "FxLayer");
        root.gameObject.AddComponent<Canvas>(); // 毎コマ動くので、ほかの HUD の描き直しを巻き込まないように分ける
        var fx = root.gameObject.AddComponent<UiFx>();
        fx.back = Layer(root, "Back");
        fx.front = Layer(root, "Front");
        static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/UI/{name}.png");
        fx.sparkle = Load("Sparkle");
        fx.heart = Load("Heart");
        fx.paper = Load("Paper");
        fx.star = LoadPanel("StarOn");
        fx.rays = Load("Rays");
        fx.praise = CreateText(fx.front, "Praise", "すごい！", 104, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 200), HudCream, scoreFont);
        fx.praise.enableVertexGradient = false; // 色で区別する
        flow.flyLayer = fx.front;
    }

    // 画面に出す日本語。ここに無い文字は表示できないので、文言を増やしたら足す
    private static string JapaneseText => FixedText + string.Concat(UiFx.Praises) + About.AllWords + string.Concat(Items.Info.Select(i => i.name + i.text)).Replace("\n", "") + string.Concat(Stages.CatNames) + string.Concat(Stages.All.Select(s => s.wish + Stages.TipText(s.tip))).Replace("\n", "")
        + (string.Concat(TitleView.HowTo) + string.Concat(Tutorial.Lines)).Replace("\n", "") + TitleView.HowToTitle + TitleView.TryLabel + Zukan.Title + Zukan.Unknown + Zukan.Found + Zukan.Complete + Zukan.New + (PartnerMode.AllWords + DailyMenu.AllWords + StampCard.AllWords + Shops.AllWords + Stories.AllWords + Words.All + Encore.AllWords + HelpHearts.AllWords + Valentine.AllWords + TimeAttack.AllWords + ModePicker.Title + SweetSets.AllWords).Replace("\n", "") + string.Concat(LoadTiers().Select(t => t.displayName)) + Ascii;
    private static readonly string Ascii = string.Concat(Enumerable.Range(0x20, 0x5F).Select(c => (char)c)) + "×＋→";
    private const string EndlessGoal = "大きなお菓子で\nパーティー！";
    private const string FixedText = "いちばん大きなお菓子あとこれだけ！新記録！パーティー回！大きなケーキでおなかすいたにゃ…少ない数でクリアすると星アップ！投以内投分でクリア！パーフェクト！あと投減らすと星つあとつでプレゼント！プレゼントだにゃ！個";

    // M PLUS Rounded 1c（SIL Open Font License。Assets/UI/Fonts/README.txt）から、使う文字だけの字形を作る
    private static TMP_FontAsset CreateJapaneseFont()
    {
        const string path = "Assets/UI/Fonts/JapaneseSDF.asset";
        AssetDatabase.DeleteAsset(path);
        var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Fonts/MPLUSRounded1c-ExtraBold.ttf");
        var font = TMP_FontAsset.CreateFontAsset(source, 90, 12, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 4096, AtlasPopulationMode.Dynamic, false);
        font.name = "JapaneseSDF";
        if (!font.TryAddCharacters(JapaneseText, out string missing)) Debug.LogError($"[Phase1] 日本語フォントに入らない文字: {missing}");
        AssetDatabase.CreateAsset(font, path);
        font.atlasTexture.name = "JapaneseSDF Atlas";
        font.material.name = "JapaneseSDF Material";
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        AssetDatabase.AddObjectToAsset(font.material, font);
        font.atlasPopulationMode = AtlasPopulationMode.Static; // 元の ttf（3.6MB）をアプリに入れない
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    // 見出し 3 つと、3 列 × 4 段の升目（1 ページ分。中身は StageFlow.ShowPage が入れる）。最後の 2 マスは「自由に遊ぶ」（エンドレスかタイムアタック）
    private static void BuildSelectPanel(GameObject hud, StageFlow flow, SweetData[] tiers, Material scoreFont, Material labelFont)
    {
        var (veil, inner, title) = CreatePanel(hud, "SelectPanel", "Select", Words.Stages, new Vector2(900, 1500), scoreFont);
        title.rectTransform.anchoredPosition += Vector2.right * 50; // 左の音のボタンから離す
        title.fontSizeMax = 92;
        flow.selectPanel = veil.gameObject;
        for (int c = 0; c < 3; c++) CreateCat(inner.parent, $"Cat{c}", c, new Vector2(0.5f, 1f), new Vector2(-342 + c * 184, -8), 230, pet: true);
        CreateSoundToggle(inner.parent, "SelectMusic", SoundToggle.Kind.Music, new Vector2(0f, 1f), new Vector2(40, -48), 116);
        CreateSoundToggle(inner.parent, "SelectSound", SoundToggle.Kind.Effects, new Vector2(0f, 1f), new Vector2(158, -48), 116);
        CreateHelp(inner.parent, new Vector2(0.5f, 1f), new Vector2(284, 80)); // 猫たちのとなり。吹き出しが音のボタンにかぶさるように、後から作る
        Vector2 top = new(0.5f, 1f), mid = new(0.5f, 0.5f), bottom = new(0.5f, 0f);

        int pages = Stages.PageStars.Length;
        float pitch = 780f / pages, wide = pitch - 14f; // ページが増えたら、見出しを細くして 1 列に収める
        flow.tabs = Enumerable.Range(0, pages).Select(p =>
        {
            Image tab = CreatePuff(inner, $"Tab{p}", "ButtonGray", mid, new Vector2((p - (pages - 1) * 0.5f) * pitch, 562), new Vector2(wide, 88));
            RectTransform locked = CreateRect(tab.transform, "Locked", mid, Vector2.zero, new Vector2(wide, 88));
            Image padlock = CreateImage(locked, "Lock", PanelPath("Lock"), mid, new Vector2(-wide * 0.36f, 3), Vector2.one * 38, Image.Type.Simple);
            Image star = CreateImage(locked, "Star", PanelPath("StarOn"), mid, new Vector2(-wide * 0.15f, 4), Vector2.one * 32, Image.Type.Simple);
            AddButton(tab, flow.SelectPage, p);
            return new StageFlow.Tab
            {
                root = tab.rectTransform, art = Picture(tab), locked = locked.gameObject, padlock = padlock.rectTransform, star = star.gameObject,
                label = CreateText(tab.transform, "Label", $"{p * Stages.PerPage + 1}-{(p + 1) * Stages.PerPage}", 42, mid, new Vector2(0, 4), new Vector2(wide - 6, 76), HudCream, labelFont),
                need = CreateText(locked, "Need", "あと10", 25, mid, new Vector2(wide * 0.21f, 3), new Vector2(84, 60), HudCream),
            };
        }).ToArray();
        flow.tabOn = LoadPanel("ButtonPink");
        flow.tabOff = LoadPanel("ButtonCaramel");
        flow.tabLocked = LoadPanel("ButtonGray");

        flow.tiles = new StageFlow.Tile[Stages.PerPage];
        for (int i = 0; i <= Stages.PerPage; i++)
        {
            bool free = i == Stages.PerPage;
            Image tile = CreatePuff(inner, free ? "FreePlay" : $"Stage{i + 1}", free ? "TileHoney" : "TileRose", mid,
                new Vector2(free ? 130 : (i % 3 - 1) * 260, 360 - i / 3 * 282), new Vector2(free ? 504 : 244, 268));
            var label = CreateText(tile.transform, "Label", free ? ModePicker.Title : (i + 1).ToString(), free ? 50 : 60, top, new Vector2(0, -6), new Vector2(free ? 480 : 240, 72), HudBrown, labelFont);
            if (free)
            {
                StageFlow.SetIcon(CreateRaw(tile.transform, "Icon", new Vector2(-168, -14), 140), tiers[^1]);
                CreateImage(tile.transform, "Timer", PanelPath("Timer"), mid, new Vector2(-94, -58), Vector2.one * 96, Image.Type.Simple);
                CreateText(tile.transform, "Goal", $"{Words.Endless}\n{TimeAttack.Title}", 38, mid, new Vector2(96, -26), new Vector2(310, 120), HudBrown).textWrappingMode = TextWrappingModes.NoWrap;
                flow.modes = hud.AddComponent<ModePicker>();
                flow.modes.mark = CreateNew(tile.transform, new Vector2(204, 108));
                AddButton(tile, flow.modes.Open);
                continue;
            }
            RawImage[] icons = Enumerable.Range(0, 2).Select(k => CreateRaw(tile.transform, $"Icon{k}", Vector2.zero, 128)).ToArray();
            flow.tiles[i] = new StageFlow.Tile
            {
                root = tile.gameObject, label = label, icons = icons,
                counts = icons.Select(icon => CreateText(icon.transform, "Count", "×2", 48, new Vector2(1f, 0f), new Vector2(38, 6), new Vector2(90, 58), HudBrown, labelFont)).ToArray(),
                stars = Enumerable.Range(0, 3).Select(k => CreateImage(tile.transform, $"Star{k}", PanelPath("StarOff"), bottom, new Vector2((k - 1) * 66, 14), Vector2.one * 60, Image.Type.Simple)).ToArray(),
            };
            AddButton(tile, flow.PlayTile, i);
        }
        veil.gameObject.SetActive(false);
    }

    // 「自由に遊ぶ」: お菓子のセットを選び、エンドレスかタイムアタックを始める
    private static void BuildModePicker(GameObject hud, StageFlow flow, SweetData[] tiers, Material scoreFont, Material labelFont)
    {
        Vector2 top = new(0.5f, 1f), mid = new(0.5f, 0.5f);
        ModePicker picker = flow.modes;
        var (veil, inner, _) = CreatePanel(hud, "ModePanel", "Mode", ModePicker.Title, new Vector2(860, 1430), scoreFont);
        picker.panel = veil.gameObject;
        picker.card = (RectTransform)inner.parent;
        (Image tile, TextMeshProUGUI best) Row(string name, string art, string label, string goal, float y, int mode)
        {
            Image tile = CreatePuff(inner, name, art, mid, new Vector2(0, y), new Vector2(706, 384));
            CreateText(tile.transform, "Label", label, 58, top, new Vector2(0, -14), new Vector2(660, 84), HudBrown, labelFont);
            CreateText(tile.transform, "Goal", goal, 46, mid, new Vector2(130, 0), new Vector2(400, 140), HudBrown).textWrappingMode = TextWrappingModes.NoWrap;
            AddButton(tile, flow.Play, mode);
            return (tile, CreateText(tile.transform, "Best", $"{Words.Best} 12,345", 44, mid, new Vector2(130, -130), new Vector2(400, 64), HudBrown, labelFont));
        }
        var (endless, endlessBest) = Row("Endless", "TileHoney", Words.Endless, EndlessGoal, 48, StageFlow.Endless);
        picker.endlessIcon = CreateRaw(endless.transform, "Icon", new Vector2(-212, -34), 246);
        StageFlow.SetIcon(picker.endlessIcon, tiers[^1]);
        var (timed, timedBest) = Row("TimeAttack", "TileRose", TimeAttack.Title, TimeAttack.Rule, -360, StageFlow.Timed);
        CreateImage(timed.transform, "Icon", PanelPath("Timer"), mid, new Vector2(-212, -30), Vector2.one * 232, Image.Type.Simple);
        picker.medal = CreateImage(timed.transform, "Medal", PanelPath("MedalGold"), mid, new Vector2(-118, -108), Vector2.one * 128, Image.Type.Simple);
        picker.tileHere = LoadPanel("TileHoney");
        picker.tileOther = LoadPanel("TileRose");
        picker.sets = SweetSets.All.Select((s, i) =>
        {
            Image set = CreatePuff(inner, $"Set{i}", "TileRose", mid, new Vector2((i - (SweetSets.All.Length - 1) * 0.5f) * 360, 460), new Vector2(346, 232));
            Image picture = CreateImage(set.transform, "Picture", SetPicture(s), mid, new Vector2(0, 28), new Vector2(300, 150), Image.Type.Simple);
            CreateText(set.transform, "Name", s.name, 40, mid, new Vector2(0, -80), new Vector2(330, 56), HudBrown).textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform locked = CreateRect(set.transform, "Locked", mid, Vector2.zero, new Vector2(330, 220));
            CreateImage(locked, "Lock", PanelPath("Lock"), mid, new Vector2(0, 54), Vector2.one * 96, Image.Type.Simple);
            Image pill = CreatePuff(locked, "Pill", "ButtonGray", mid, new Vector2(0, -26), new Vector2(210, 54));
            CreateText(pill.transform, "Left", Shops.Left, 34, mid, new Vector2(-62, 2), new Vector2(90, 54), HudCream).textWrappingMode = TextWrappingModes.NoWrap;
            CreateImage(pill.transform, "Star", PanelPath("StarOn"), mid, new Vector2(4, 3), Vector2.one * 48, Image.Type.Simple);
            var card = new ModePicker.SetCard
            {
                root = set.rectTransform, art = Picture(set), picture = picture, locked = locked.gameObject,
                need = CreateText(pill.transform, "Need", "35", 38, mid, new Vector2(62, 2), new Vector2(80, 54), HudCream),
                check = CreateImage(set.transform, "Check", PanelPath("Check"), mid, new Vector2(-146, 90), Vector2.one * 84, Image.Type.Simple).gameObject,
                fresh = CreateNew(set.transform, new Vector2(132, 100)),
            };
            AddButton(set, picker.ChooseSet, i);
            return card;
        }).ToArray();
        picker.note = CreateText(inner, "Note", SweetSets.Pick, 40, mid, new Vector2(0, 292), new Vector2(700, 60), HudBrown);
        FitText(picker.note, 28, 40);
        picker.endlessBest = endlessBest;
        picker.timedBest = timedBest;
        veil.gameObject.SetActive(false);
    }

    // タイムアタック: 残り 10 秒の大きな数字、ポーズ中のお知らせ、結果のメダル。時計は「残り」のカードに出す
    private static void BuildTimeAttack(GameObject hud, StageFlow flow, SweetSpawner spawner, Tutorial tutorial, Material scoreFont, Material labelFont)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var timed = hud.AddComponent<TimeAttack>();
        flow.modes.timed = timed;
        timed.flow = flow;
        timed.spawner = spawner;
        timed.talk = tutorial;
        timed.medalOn = new[] { "MedalBronze", "MedalSilver", "MedalGold" }.Select(LoadPanel).ToArray();
        timed.medalOff = LoadPanel("MedalOff");
        timed.count = CreateText(hud.transform, "Countdown", "10", 420, mid, new Vector2(0, 40), new Vector2(900, 520), HudCream, scoreFont);
        timed.count.transform.SetSiblingIndex(flow.throwsCard.transform.GetSiblingIndex()); // カードやパネルの後ろ
        timed.count.gameObject.SetActive(false);
        Transform pause = hud.GetComponent<PauseMenu>().panel.transform;
        timed.hiddenNote = CreateText(pause, "HiddenNote", TimeAttack.Hidden, 40, mid, new Vector2(0, -650), new Vector2(900, 130), HudCream).gameObject;
        timed.hiddenNote.SetActive(false);
        RectTransform row = CreateRect(flow.resultBox.transform, "Medals", mid, new Vector2(0, -34), new Vector2(580, 230));
        timed.resultRow = row.gameObject;
        timed.resultMedals = Enumerable.Range(0, 3).Select(i => CreateImage(row, $"Medal{i}", PanelPath("MedalOff"), mid, new Vector2((i - 1) * 188, 24), Vector2.one * 170, Image.Type.Simple)).ToArray();
        timed.resultGoals = Enumerable.Range(0, 3).Select(i => CreateText(row, $"Goal{i}", "10,000", 38, mid, new Vector2((i - 1) * 188, -86), new Vector2(184, 56), HudBrown, labelFont)).ToArray();
        row.gameObject.SetActive(false);
    }

    private static RawImage CreateRaw(Transform parent, string name, Vector2 pos, float size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var raw = go.AddComponent<RawImage>();
        raw.raycastTarget = false;
        raw.rectTransform.anchoredPosition = pos;
        raw.rectTransform.sizeDelta = new Vector2(size, size);
        return raw;
    }

    private static Image CreateMenuButton(Transform parent, string name, string label, float y, string color, Material font)
    {
        Image image = CreatePuff(parent, name, "Button" + color, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(470, 140));
        CreateText(image.transform, "Label", label, 62, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(430, 100), HudCream, font);
        return image;
    }

    private static void AddButton(Image image, UnityEngine.Events.UnityAction onClick) =>
        UnityEditor.Events.UnityEventTools.AddPersistentListener(MakeButton(image).onClick, onClick);

    private static void AddButton(Image image, UnityEngine.Events.UnityAction<int> onClick, int value) =>
        UnityEditor.Events.UnityEventTools.AddIntPersistentListener(MakeButton(image).onClick, onClick, value);

    private static Button MakeButton(Image image)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image.transform.Find("Art") != null ? Picture(image) : image;
        image.gameObject.AddComponent<Squish>();
        var nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        return button;
    }

    // ボタンの名前ごとの、押したときの音
    private static UiSound.Kind ButtonSound(string name) => name switch
    {
        "NextCard" or "RainbowButton" or "PawButton" or "Tab0" or "Tab1" or "Tab2" or "Tab3" or "Tab4" or "Shop0" or "Shop1" or "Shop2" or "Shop3" or "Shop4" or "Shop5" or "Shop6" or "Prize0" or "Prize1" or "Prize2" or "Prize3" or "Set0" or "Set1" => UiSound.Kind.None,
        _ when name.StartsWith("Story") && char.IsDigit(name[^1]) => UiSound.Kind.None, // 使えたかどうかで音が変わる
        "TitleStartButton" or "StartButton" or "NextStageButton" or "TryButton" or "Endless" or "TimeAttack" or "EncoreButton" or "EncoreAdButton" => UiSound.Kind.Go,
        _ when name.EndsWith("Close") => UiSound.Kind.Back,
        _ when (name.StartsWith("Stage") || name.StartsWith("Partner")) && char.IsDigit(name[^1]) => UiSound.Kind.Go, // ステージの升目と、相方の猫
        _ => UiSound.Kind.Tap,
    };

    // 効果音（ArtSource/scripts/generate_sounds.py で生成）
    private static void BuildSound()
    {
        var sound = new GameObject("Sound").AddComponent<SoundPlayer>();
        sound.throwClip = LoadSound("Throw");
        sound.landClip = LoadSound("Land");
        sound.bumpClips = Enumerable.Range(1, 3).Select(i => LoadSound($"Bump_{i}")).ToArray();
        sound.mergeClips = Enumerable.Range(2, 10).Select(t => LoadSound($"Merge_{t}")).ToArray();
        sound.gameOverClip = LoadSound("GameOver");
        sound.deliverClip = LoadSound("Deliver");
        sound.clearClip = LoadSound("Clear");
        sound.swapClip = LoadSound("Swap");
        sound.openBoxClip = LoadSound("OpenBox");
        sound.eatClip = LoadSound("Eat");
        sound.meowClip = LoadSound("Meow");
        sound.punchClip = LoadSound("Punch");
        sound.starClip = LoadSound("Star");
        sound.jellyClip = LoadSound("Jelly");
        sound.jellyGoneClip = LoadSound("JellyGone");
        sound.squeakClip = LoadSound("Squeak");
        sound.honeyClip = LoadSound("Honey");
        sound.spinClip = LoadSound("Spin");
        sound.purrClip = LoadSound("Purr");
        sound.stampClip = LoadSound("Stamp");
        sound.tickClip = LoadSound("Tick");
        sound.timeUpClip = LoadSound("TimeUp");
        sound.chocoClip = LoadSound("Choco");
        sound.chocoInClip = LoadSound("ChocoIn");
        sound.storyClips = Enum.GetNames(typeof(SoundPlayer.StorySound)).Select(n => LoadSound(n)).ToArray();
        sound.rainClip = LoadSound("Rain");
        new GameObject("UiSound").AddComponent<UiSound>().clips = new[] { "Tap", "Go", "Back", "Nope" }.Select(n => LoadSound($"Button_{n}")).ToArray();
        var music = new GameObject("Music").AddComponent<Music>();
        music.menuClip = LoadSound("Bgm", true);      // generate_bgm.py で生成
        music.playClip = LoadSound("Bgm_Play", true); // generate_bgm_play.py で生成
    }

    private static AudioClip LoadSound(string name, bool music = false)
    {
        string path = $"Assets/Audio/{name}.wav";
        if (AssetImporter.GetAtPath(path) is AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; // 短い音なので展開しておき、遅れなく鳴らす
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.6f;
            settings.preloadAudioData = true; // 起動時に読んでおく（鳴らす瞬間に読み込むと、最初の 1 回が遅れる）
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogError($"[Phase1] 効果音が見つかりません: {path}");
        return clip;
    }

    // 合成のキラキラ
    private static void BuildMergeEffect()
    {
        var go = new GameObject("MergeEffect");
        var fx = go.AddComponent<MergeEffect>();
        fx.flash = CreateParticles(go.transform, "Flash", "Flash", AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f), 0f, 20);
        // お菓子の後ろで回す。速く広がって、ゆっくり消える
        fx.rays = CreateParticles(go.transform, "Rays", "Rays", new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.1f)), 0f, -10);
        fx.glows = CreateParticles(go.transform, "Glows", "Glow", AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f), 0.10f, 21);
        var steady = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.9f, 1f), new Keyframe(1f, 0f));
        fx.petals = CreateParticles(go.transform, "Petals", "Petal", steady, 0f, -65); // 奥のケーキより手前、お菓子より後ろ
        fx.leaves = CreateParticles(go.transform, "Leaves", "Leaf", steady, 0f, -65);
        fx.snows = CreateParticles(go.transform, "Snows", "Snow", steady, 0f, -65);
        fx.hearts = CreateParticles(go.transform, "Hearts", "Heart", steady, 0f, -65);
        fx.bubbles = CreateParticles(go.transform, "Bubbles", "Bubble", steady, 0f, -65);
        fx.stars = CreateParticles(go.transform, "Stars", "Star", new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)), 0.22f, 22);
    }

    private static ParticleSystem CreateParticles(Transform parent, string name, string texture, AnimationCurve size, float gravity, int queueOffset)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = true;
        main.loop = true; // 発生はスクリプトからの Emit だけ。止まらないよう動かし続ける
        main.maxParticles = 400;
        main.gravityModifier = gravity;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, size);
        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = name is not ("Flash" or "Rays" or "Petals" or "Leaves" or "Snows" or "Hearts" or "Bubbles");
        drag.drag = 1.6f;
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, name == "Flash" ? 0.1f : 0.55f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        Material mat = GetOrCreateMaterial($"Assets/Materials/Effect{texture}.mat", "Universal Render Pipeline/Particles/Unlit", Color.white);
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Effects/{texture}.png");
        MakeTransparentUnlit(mat, queueOffset);
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
        rend.maxParticleSize = 3f;
        return ps;
    }

    private static Material CreateOutlineFontMaterial(string path, float outlineWidth, float dilate, TMP_FontAsset font = null)
    {
        if (font == null) font = TMP_Settings.defaultFontAsset;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = font.material.shader;
        mat.SetTexture(ShaderUtilities.ID_MainTex, font.material.GetTexture(ShaderUtilities.ID_MainTex));
        foreach (int id in new[] { ShaderUtilities.ID_GradientScale, ShaderUtilities.ID_TextureWidth, ShaderUtilities.ID_TextureHeight }) mat.SetFloat(id, font.material.GetFloat(id));
        if (outlineWidth > 0f) mat.EnableKeyword(ShaderUtilities.Keyword_Outline); // これが無いと縁取りの設定は無視される
        else mat.DisableKeyword(ShaderUtilities.Keyword_Outline);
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
        tmp.font = hudFont;
        if (fontMaterial == null || fontMaterial == hudFont.material) fontMaterial = color == HudCream ? creamFont : hudFont.material;
        tmp.fontSharedMaterial = fontMaterial;
        if (fontMaterial != creamFont && color == HudCream) // 見出しは、クリームのような濃淡をつける
        {
            tmp.enableVertexGradient = true;
            tmp.colorGradient = new VertexGradient(Color.white, Color.white, new Color(1f, 0.83f, 0.78f), new Color(1f, 0.83f, 0.78f));
        }
        var rt = tmp.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }
}
