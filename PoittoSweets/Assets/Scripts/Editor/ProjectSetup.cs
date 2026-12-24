using UnityEditor;
using UnityEngine;

public static class ProjectSetup
{
    // PLAN.md §3.4 / §4 / §7.3 の初期値。直径は前ティアの約 1.2 倍、スコアは倍々 + 最大ティア 1000
    // 半径は T8 直径がフィールド幅 3.6 の約 52% に収まるスケール（モックの奥の大ケーキと同等比率）
    private static readonly (int tier, string assetName, string display, float radius, float mass, int score, float weight)[] Tiers =
    {
        (1, "Sweet_T01_MacaronMint", "ミントマカロン", 0.27f, 0.85f, 0, 4f),
        (2, "Sweet_T02_MacaronPink", "ピンクマカロン", 0.34f, 1.1f, 5, 3f),
        (3, "Sweet_T03_ChocoPuff", "チョコシュー", 0.42f, 1.5f, 10, 2f),
        (4, "Sweet_T04_Cupcake", "カップケーキ", 0.52f, 2.2f, 20, 1f),
        (5, "Sweet_T05_RollCake", "ロールケーキ", 0.66f, 3.3f, 40, 0f),
        (6, "Sweet_T06_Shortcake", "ショートケーキ", 0.86f, 5f, 80, 0f),
        (7, "Sweet_T07_DecorationCake", "デコレーションケーキ", 1.11f, 7.5f, 160, 0f),
        (8, "Sweet_T08_WholeCake", "ホールケーキ", 1.45f, 11f, 320, 0f),
        (9, "Sweet_T09_GrandCake", "グランドいちごケーキ", 1.88f, 17f, 1000, 0f),
    };

    [MenuItem("PoittoSweets/プロジェクト初期セットアップ")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[ProjectSetup] Play 中は実行できません。■ ボタンで Play を停止してから実行してください");
            return;
        }

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        // Unity 6 の Personal ライセンスで許可されている（PLAN.md §8.1）
        PlayerSettings.SplashScreen.showUnityLogo = false;

        const string dir = "Assets/ScriptableObjects/SweetData";
        if (!AssetDatabase.IsValidFolder(dir))
        {
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "SweetData");
        }

        int created = 0;
        foreach (var t in Tiers)
        {
            string path = $"{dir}/{t.assetName}.asset";
            var data = AssetDatabase.LoadAssetAtPath<SweetData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<SweetData>();
                AssetDatabase.CreateAsset(data, path);
                created++;
            }
            data.tier = t.tier;
            data.displayName = t.display;
            data.radius = t.radius;
            data.mass = t.mass;
            data.scoreOnMerge = t.score;
            data.dropWeight = t.weight;
            EditorUtility.SetDirty(data);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[ProjectSetup] 完了: SweetData 新規 {created} 件 / 既存は最新値で更新 / 縦画面固定 / Unity ロゴ非表示");
    }
}
