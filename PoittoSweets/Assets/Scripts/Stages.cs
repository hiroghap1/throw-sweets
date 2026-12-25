using UnityEngine;

/// <summary>
/// ステージの内容。注文の品を合成で作ると届く。すべて届ければクリア。
/// bag は手元に出るお菓子の組み合わせ。順番だけ混ぜて出し切り、また混ぜる（くじ引きと違い、運で大きく差がつかない）。
/// 注文の品がそのまま手元に出ないよう、注文より小さいものだけを入れる。
/// 投げる数と星の基準は BalanceSim の -simStages で測って決める。
/// wish / hint の文字は、シーンの組み立てのときに日本語フォントへ自動で入る。
/// </summary>
public static class Stages
{
    /// <summary>白 / 茶トラ / はちわれ</summary>
    public static readonly string[] CatNames = { "ミルク", "キャラメル", "クッキー" };

    public class Stage
    {
        public (int tier, int count)[] orders;
        public int[] bag;
        /// <summary>投げられる数</summary>
        public int throws;
        /// <summary>この数以内でクリアすると星 3 つ / 2 つ</summary>
        public int star3, star2;
        /// <summary>注文する猫（CatNames と CatView.coats の番号）</summary>
        public int cat;
        /// <summary>猫のことば</summary>
        public string wish;
        /// <summary>始める前のヒント</summary>
        public string hint = "NEXTをタップすると 入れ替え！";
        /// <summary>カウンターに置く箱。中身のティア、あと何回で開くか（2 = リボンつき）、場所</summary>
        public (int tier, int locks, float x, float z)[] boxes = { };
        /// <summary>最後のステージ: 奥のケーキのまわりで、みんなでお祝いする</summary>
        public bool party;

        public int Stars(int used) => used <= star3 ? 3 : used <= star2 ? 2 : 1;
    }

    private const string BoxHint = "箱のとなりで くっつけると ひらく！", RibbonHint = "リボンの箱は 2回で ひらく！";

    public static readonly Stage[] All =
    {
        // 投げて合わせる
        new() { orders = new[] { (3, 1) }, bag = new[] { 1, 1, 2, 2 }, throws = 8, star3 = 3, star2 = 5,
            cat = 0, wish = "シュークリームが\n食べたいにゃ！" },
        // 合わせたものを、また合わせる
        new() { orders = new[] { (4, 1) }, bag = new[] { 1, 1, 2, 2, 2 }, throws = 16, star3 = 8, star2 = 11,
            cat = 1, wish = "いちごクリームの\nカップケーキ\nくださいにゃ！" },
        // 同じ品を 2 つ
        new() { orders = new[] { (4, 2) }, bag = new[] { 1, 1, 2, 2, 3, 3 }, throws = 18, star3 = 9, star2 = 12,
            cat = 2, wish = "おともだちと\nふたりで\n食べたいにゃ！" },
        // ちがう品を 2 つ
        new() { orders = new[] { (5, 1), (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 30, star3 = 18, star2 = 23,
            cat = 0, wish = "チョコと いちご\nどっちも\n食べたいにゃ〜" },
        // 大きなケーキ
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 42, star3 = 25, star2 = 33,
            cat = 1, wish = "きょうは ごほうび！\nショートケーキが\nいいにゃ！" },
        // 箱: 開けると、残り半分で済む
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 32, star3 = 15, star2 = 22,
            boxes = new[] { (6, 1, 0f, 5.4f) }, hint = BoxHint,
            cat = 2, wish = "箱の中の お菓子を\nおこして\nほしいにゃ！" },
        // 箱が 2 つ
        new() { orders = new[] { (6, 2) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 24, star3 = 14, star2 = 17,
            boxes = new[] { (5, 1, -1.1f, 5.4f), (5, 1, 1.1f, 5.4f) }, hint = BoxHint,
            cat = 0, wish = "いちごロール\n2本 ほしいにゃ！\nぜったい 2本！" },
        // リボンの箱（2 回で開く）
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 40, star3 = 20, star2 = 26,
            boxes = new[] { (7, 2, 0f, 5.0f) }, hint = RibbonHint,
            cat = 1, wish = "リボンの箱を\nあけるの\nてつだってにゃ！" },
        // リボンの箱と、ふつうの箱
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 3, 4, 4, 5, 5 }, throws = 48, star3 = 23, star2 = 33,
            boxes = new[] { (8, 2, 0f, 5.8f), (6, 1, -1.5f, 4.0f), (6, 1, 1.5f, 4.0f) }, hint = RibbonHint,
            cat = 2, wish = "チョコの\n2だんケーキ！\nゆめみたいにゃ〜" },
        // グランドいちごケーキ。箱を全部開けておけば、最後のひと押しで次々に合わさる
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 28, star3 = 13, star2 = 19,
            boxes = new[] { (10, 2, 0f, 6.7f), (9, 2, -1.3f, 5.2f), (8, 1, 1.3f, 5.2f) }, hint = RibbonHint, party = true,
            cat = 0, wish = "みんなで パーティー！\nいちばん 大きな\nケーキが いいにゃ！" },
    };
}

/// <summary>ステージごとの星、エンドレスの最高点、アイテム。自動テストでは保存せず、終わるまで覚えておくだけにする（遊んでいる人の記録を汚さないため）</summary>
public static class Progress
{
    public static int Stars(int stage) => Load($"stars_{stage}");
    public static int Best => Load("best_endless");

    public static void SaveStars(int stage, int stars)
    {
        if (stars > Stars(stage)) Save($"stars_{stage}", stars);
    }

    public static void SaveBest(int score)
    {
        if (score > Best) Save("best_endless", score);
    }

#if POITTO_AUTOPLAY
    private static bool Trial => true;
#else
    private static bool Trial => Application.isBatchMode;
#endif
    private static readonly System.Collections.Generic.Dictionary<string, int> trial = new();

    public static int Load(string key, int fallback = 0) => !Trial ? PlayerPrefs.GetInt(key, fallback) : trial.TryGetValue(key, out int v) ? v : fallback;

    public static void Save(string key, int value)
    {
        if (Trial)
        {
            trial[key] = value;
            return;
        }
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }
}
