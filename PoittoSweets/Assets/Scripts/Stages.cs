using UnityEngine;

/// <summary>
/// ステージの内容。注文の品を合成で作ると届く。すべて届ければクリア。
/// maxDrop は手元に出るいちばん大きいティア。注文の品がそのまま手元に出ないよう、注文より小さくする。
/// 投げる数と星の基準は BalanceSim の -simStages で測って決める。
/// </summary>
public static class Stages
{
    public class Stage
    {
        public (int tier, int count)[] orders;
        public int maxDrop;
        /// <summary>投げられる数</summary>
        public int throws;
        /// <summary>この数以内でクリアすると星 3 つ / 2 つ</summary>
        public int star3, star2;

        public int Stars(int used) => used <= star3 ? 3 : used <= star2 ? 2 : 1;
    }

    public static readonly Stage[] All =
    {
        new() { orders = new[] { (3, 1) }, maxDrop = 2, throws = 10, star3 = 3, star2 = 5 }, // 投げて合わせる
        new() { orders = new[] { (4, 1) }, maxDrop = 2, throws = 18, star3 = 8, star2 = 12 }, // 合わせたものを、また合わせる
        new() { orders = new[] { (4, 2) }, maxDrop = 3, throws = 22, star3 = 8, star2 = 13 }, // 同じ品を 2 つ
        new() { orders = new[] { (5, 1), (6, 1) }, maxDrop = 4, throws = 38, star3 = 22, star2 = 29 }, // ちがう品を 2 つ
        new() { orders = new[] { (8, 1) }, maxDrop = 5, throws = 65, star3 = 38, star2 = 52 }, // 大きなケーキ
    };
}

/// <summary>ステージごとの星と、エンドレスの最高点。自動テストでは保存しない（作業中のエディタの記録を汚さないため）</summary>
public static class Progress
{
    public static int Stars(int stage) => PlayerPrefs.GetInt($"stars_{stage}", 0);
    public static int Best => PlayerPrefs.GetInt("best_endless", 0);

    public static void SaveStars(int stage, int stars)
    {
        if (stars > Stars(stage)) Save($"stars_{stage}", stars);
    }

    public static void SaveBest(int score)
    {
        if (score > Best) Save("best_endless", score);
    }

    private static void Save(string key, int value)
    {
        if (Application.isBatchMode) return;
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }
}
