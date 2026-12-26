using UnityEditor;
using UnityEngine;

public static class ProjectSetup
{
    // PLAN.md §3.4 / §4 / §7.3 の初期値。直径は前ティアの約 1.2 倍、スコアは倍々 + 最大ティア 1000
    // 半径の決め方（BalanceSim で測って決めた）
    //   全体に大きいと、エンドレスで一番大きいケーキを作る場所が残らない
    //   T9 は 1.23 以上: 奥の幅（±2.45）に 2 つ並びきらない大きさ。これより小さいと、左右の壁ぎわに 1 つずつ収まって、くっつかないまま詰まる
    private static readonly (int tier, string assetName, string display, float radius, float mass, int score, float weight)[] Tiers =
    {
        (1, "Sweet_T01_MacaronMint", "ミントマカロン", 0.26f, 0.85f, 0, 3f),
        (2, "Sweet_T02_MacaronPink", "ピンクマカロン", 0.325f, 1.1f, 5, 3f),
        (3, "Sweet_T03_ChocoPuff", "チョコシュー", 0.405f, 1.5f, 10, 2.5f),
        (4, "Sweet_T04_CupcakePink", "ピンクカップケーキ", 0.485f, 2.1f, 20, 2f),
        (5, "Sweet_T05_CupcakeChoco", "チョコカップケーキ", 0.575f, 2.8f, 30, 1.5f),
        (6, "Sweet_T06_RollCakePink", "ピンクロールケーキ", 0.69f, 3.6f, 50, 0f),
        (7, "Sweet_T07_RollCakeChoco", "チョコロールケーキ", 0.83f, 4.5f, 70, 0f),
        (8, "Sweet_T08_Shortcake", "ショートケーキ", 1.01f, 5.8f, 100, 0f),
        (9, "Sweet_T09_DecorationCake", "デコレーションケーキ", 1.24f, 7.8f, 180, 0f),
        (10, "Sweet_T10_WholeCake", "ホールケーキ", 1.5f, 11f, 320, 0f),
        (11, "Sweet_T11_GrandCake", "グランドいちごケーキ", 1.82f, 17f, 1000, 0f),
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
