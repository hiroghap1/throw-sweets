using UnityEngine;

/// <summary>
/// ステージの内容。注文の品を合成で作ると届く。すべて届ければクリア。
/// bag は手元に出るお菓子の組み合わせ。順番だけ混ぜて出し切り、また混ぜる（くじ引きと違い、運で大きく差がつかない）。
/// 注文の品がそのまま手元に出ないよう、注文より小さいものだけを入れる。
/// 投げる数と星の基準は BalanceSim の -simStages で測って決める。
/// </summary>
public static class Stages
{
    public class Stage
    {
        public (int tier, int count)[] orders;
        public int[] bag;
        /// <summary>投げられる数</summary>
        public int throws;
        /// <summary>この数以内でクリアすると星 3 つ / 2 つ</summary>
        public int star3, star2;

        public int Stars(int used) => used <= star3 ? 3 : used <= star2 ? 2 : 1;
    }

    public static readonly Stage[] All =
    {
        new() { orders = new[] { (3, 1) }, bag = new[] { 1, 1, 2, 2 }, throws = 8, star3 = 3, star2 = 5 }, // 投げて合わせる
        new() { orders = new[] { (4, 1) }, bag = new[] { 1, 1, 2, 2, 2 }, throws = 16, star3 = 8, star2 = 11 }, // 合わせたものを、また合わせる
        new() { orders = new[] { (4, 2) }, bag = new[] { 1, 1, 2, 2, 3, 3 }, throws = 18, star3 = 9, star2 = 12 }, // 同じ品を 2 つ
        new() { orders = new[] { (5, 1), (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 30, star3 = 18, star2 = 23 }, // ちがう品を 2 つ
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 42, star3 = 25, star2 = 33 }, // 大きなケーキ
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
