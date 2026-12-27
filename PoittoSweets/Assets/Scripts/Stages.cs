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
        public Tip tip;
        /// <summary>カウンターに置く箱。中身のティア、あと何回で開くか（2 = リボンつき）、場所</summary>
        public (int tier, int locks, float x, float z)[] boxes = { };
        /// <summary>道をふさぐプリン。何回ぶつけると消えるか（1〜3。大きさも変わる）、場所</summary>
        public (int size, float x, float z)[] puddings = { };
        /// <summary>左右に走りまわるねずみ。速さ（m/s）、場所</summary>
        public (float speed, float z)[] mice = { };
        /// <summary>はちみつの水たまり。お菓子を 1 こだけ止め、そこで合わせると 2 だん大きくなる。場所</summary>
        public (float x, float z)[] honey = { };
        /// <summary>くるくる回るお皿。お菓子を 3 こまで乗せ、そこで合わせると投げる数が 1 つ増える。場所</summary>
        public (float x, float z)[] plates = { };
        /// <summary>区切りのステージ: 奥のケーキのまわりで、みんなでお祝いする</summary>
        public bool party;

        public int Stars(int used) => used <= star3 ? 3 : used <= star2 ? 2 : 1;
    }

    public enum Tip { Swap, Box, Ribbon, Pudding, Mouse, Jump, Rainbow, Honey, Plate }

    public static string TipText(Tip tip) => tip switch
    {
        Tip.Box => "となりで くっつけると ひらく！",
        Tip.Ribbon => "リボンは 2回で ひらく！",
        Tip.Pudding => "ぶつけると 小さくなるにゃ！",
        Tip.Mouse => "ねずみの すきまを ねらって！",
        Tip.Jump => "高く なげると とびこえる！",
        Tip.Rainbow => "なんにでも くっつくにゃ！",
        Tip.Honey => "はちみつで 2だんアップ！",
        Tip.Plate => "お皿で くっつけると のこり +1！",
        _ => "「つぎ」をタップすると 入れ替え！",
    };

    /// <summary>ステージ選択の 1 ページに並ぶ数</summary>
    public const int PerPage = 10;
    /// <summary>ページが開くのに必要な、星の合計</summary>
    public static readonly int[] PageStars = { 0, 10, 25, 45, 70 };
    public static int Page(int stage) => (stage - 1) / PerPage;
    public static bool IsOpen(int page) => Progress.TotalStars >= PageStars[page];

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
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 48, star3 = 30, star2 = 35,
            cat = 1, wish = "きょうは ごほうび！\nショートケーキが\nいいにゃ！" },
        // 箱: 開けると、残り半分で済む
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 34, star3 = 17, star2 = 23,
            boxes = new[] { (6, 1, 0f, 5.4f) }, tip = Tip.Box,
            cat = 2, wish = "箱の中の お菓子を\nおこして\nほしいにゃ！" },
        // 箱が 2 つ
        new() { orders = new[] { (6, 2) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 26, star3 = 16, star2 = 20,
            boxes = new[] { (5, 1, -1.0f, 5.4f), (5, 1, 1.0f, 5.4f) }, tip = Tip.Box,
            cat = 0, wish = "いちごロール\n2本 ほしいにゃ！\nぜったい 2本！" },
        // リボンの箱（2 回で開く）
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 42, star3 = 24, star2 = 31,
            boxes = new[] { (7, 2, 0f, 5.0f) }, tip = Tip.Ribbon,
            cat = 1, wish = "リボンの箱を\nあけるの\nてつだってにゃ！" },
        // リボンの箱と、ふつうの箱
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 3, 4, 4, 5, 5 }, throws = 52, star3 = 27, star2 = 37,
            boxes = new[] { (8, 2, 0f, 5.8f), (6, 1, -1.35f, 4.0f), (6, 1, 1.35f, 4.0f) }, tip = Tip.Ribbon,
            cat = 2, wish = "チョコの\n2だんケーキ！\nゆめみたいにゃ〜" },
        // グランドいちごケーキ。箱を全部開けておけば、最後のひと押しで次々に合わさる
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 36, star3 = 16, star2 = 22,
            boxes = new[] { (10, 2, 0f, 6.7f), (9, 2, -1.1f, 5.2f), (8, 1, 1.1f, 5.2f) }, tip = Tip.Ribbon, party = true,
            cat = 0, wish = "みんなで パーティー！\nいちばん 大きな\nケーキが いいにゃ！" },

        // ---- 11〜20: ぶつけると小さくなるプリン ----
        new() { orders = new[] { (5, 1) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 16, star3 = 9, star2 = 12,
            puddings = new[] { (3, 0f, 4.8f) }, tip = Tip.Pudding,
            cat = 1, wish = "ぷるぷるの\nプリンが\nとおせんぼにゃ！" },
        new() { orders = new[] { (4, 3) }, bag = new[] { 1, 1, 2, 2, 3, 3 }, throws = 18, star3 = 11, star2 = 13,
            puddings = new[] { (2, -1.2f, 4.6f), (2, 1.2f, 4.6f) }, tip = Tip.Pudding,
            cat = 2, wish = "カップケーキを\n3こ！\nみんなの ぶんにゃ" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 2, 3, 3, 4, 4 }, throws = 34, star3 = 21, star2 = 27,
            puddings = new[] { (1, -1.5f, 4.2f), (2, 0f, 4.8f), (1, 1.5f, 4.2f) }, tip = Tip.Pudding,
            cat = 0, wish = "プリンの むこうに\nぽいっと\nしてほしいにゃ" },
        // プリンの奥に箱。先にプリンをどかす
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 36, star3 = 18, star2 = 25,
            boxes = new[] { (6, 1, 0f, 6.2f) }, puddings = new[] { (3, 0f, 4.4f) }, tip = Tip.Box,
            cat = 1, wish = "プリンの うしろに\n箱が\nかくれてるにゃ！" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 38, star3 = 24, star2 = 30,
            puddings = new[] { (3, -1.1f, 4.6f), (3, 1.1f, 4.6f) }, tip = Tip.Jump,
            cat = 2, wish = "おきゃくさまに\nショートケーキを\nだすにゃ！" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 22, star3 = 15, star2 = 18,
            boxes = new[] { (5, 2, -1.15f, 5.6f), (5, 2, 1.15f, 5.6f) }, puddings = new[] { (2, 0f, 4.4f) }, tip = Tip.Ribbon,
            cat = 0, wish = "リボンの箱が\nふたつ！\nわくわくするにゃ" },
        new() { orders = new[] { (5, 2), (7, 1) }, bag = new[] { 2, 2, 3, 3, 4, 4 }, throws = 41, star3 = 27, star2 = 32,
            puddings = new[] { (2, -1.4f, 5.2f), (3, 0f, 4.2f), (2, 1.4f, 5.2f) }, tip = Tip.Pudding,
            cat = 1, wish = "チョコの おやつを\nいっぱい\n食べたいにゃ〜" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 32, star3 = 16, star2 = 22,
            boxes = new[] { (7, 2, 0f, 6.0f) }, puddings = new[] { (2, -1.0f, 4.4f), (2, 1.0f, 4.4f) }, tip = Tip.Ribbon,
            cat = 2, wish = "ぷるぷるの\nむこうに\nおたからにゃ！" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 3, 4, 4, 5, 5 }, throws = 38, star3 = 21, star2 = 26,
            boxes = new[] { (8, 2, 0f, 6.4f), (6, 1, 1.35f, 5.0f) }, puddings = new[] { (3, -0.9f, 4.4f) }, tip = Tip.Ribbon,
            cat = 0, wish = "おたんじょうびの\n2だんケーキを\nおねがいにゃ！" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 40, star3 = 12, star2 = 22,
            boxes = new[] { (10, 2, 0f, 6.7f), (9, 2, -1.1f, 5.2f), (8, 1, 1.1f, 5.2f) }, puddings = new[] { (1, -1.5f, 3.8f), (1, 1.5f, 3.8f) }, tip = Tip.Pudding, party = true,
            cat = 1, wish = "プリンパーティー！\n大きな ケーキも\nわすれずににゃ" },

        // ---- 21〜30: 左右に走りまわる、ゼンマイのねずみ ----
        new() { orders = new[] { (5, 1) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 17, star3 = 8, star2 = 10,
            mice = new[] { (1.1f, 4.4f) }, tip = Tip.Mouse,
            cat = 2, wish = "ゼンマイねずみが\nはしりだしたにゃ！\nまてまて〜！" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 2, 2, 3, 3, 4, 4 }, throws = 25, star3 = 16, star2 = 19,
            mice = new[] { (1.6f, 4.0f) }, tip = Tip.Jump,
            cat = 0, wish = "ねずみに\nまけないで\nロールケーキ 2本！" },
        new() { orders = new[] { (4, 2), (6, 1) }, bag = new[] { 2, 2, 3, 3 }, throws = 36, star3 = 19, star2 = 23,
            mice = new[] { (1.2f, 3.4f), (1.2f, 5.0f) }, tip = Tip.Mouse,
            cat = 1, wish = "ねずみが 2ひき！\nめが まわるにゃ〜" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 30, star3 = 17, star2 = 21,
            boxes = new[] { (6, 1, 0f, 5.8f) }, mice = new[] { (1.5f, 4.0f) }, tip = Tip.Box,
            cat = 2, wish = "ねずみが 箱を\nまもってるにゃ！\nあけてほしいにゃ" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 38, star3 = 23, star2 = 30,
            puddings = new[] { (2, -1.2f, 5.0f), (2, 1.2f, 5.0f) }, mice = new[] { (1.4f, 3.6f) }, tip = Tip.Pudding,
            cat = 0, wish = "プリンと ねずみの\nおいかけっこ\nたのしいにゃ！" },
        new() { orders = new[] { (7, 2) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 27, star3 = 17, star2 = 20,
            boxes = new[] { (6, 1, -1.15f, 5.6f), (6, 1, 1.15f, 5.6f) }, mice = new[] { (1.8f, 4.0f) }, tip = Tip.Jump,
            cat = 1, wish = "チョコロールを\n2本！\nはんぶんこにゃ" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 3, 4, 4, 5, 5 }, throws = 46, star3 = 18, star2 = 27,
            boxes = new[] { (8, 2, 0f, 6.2f) }, mice = new[] { (1.3f, 3.4f), (1.3f, 4.6f) }, tip = Tip.Ribbon,
            cat = 2, wish = "2だんケーキで\nおいわい\nするんだにゃ！" },
        new() { orders = new[] { (6, 1), (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 42, star3 = 27, star2 = 34,
            puddings = new[] { (3, 0f, 5.2f) }, mice = new[] { (2.0f, 3.6f) }, tip = Tip.Mouse,
            cat = 0, wish = "はやい ねずみに\nきをつけて\nほしいにゃ！" },
        new() { orders = new[] { (10, 1) }, bag = new[] { 3, 4, 4, 5, 5, 6 }, throws = 48, star3 = 28, star2 = 36,
            boxes = new[] { (9, 2, 0f, 6.5f), (7, 1, -1.25f, 5.0f) }, puddings = new[] { (2, 1.2f, 4.8f) }, mice = new[] { (1.5f, 3.4f) }, tip = Tip.Ribbon,
            cat = 1, wish = "まんまるの\nいちごケーキ！\nひとりじめにゃ" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 40, star3 = 16, star2 = 25,
            boxes = new[] { (10, 1, 0f, 7.0f), (9, 1, -1.2f, 5.4f), (8, 1, 1.2f, 5.4f) }, mice = new[] { (1.4f, 4.0f) }, tip = Tip.Jump, party = true,
            cat = 2, wish = "ねずみも いっしょに\nいちばん 大きな\nパーティーにゃ！" },

        // ---- 31〜40: お菓子が止まり、そこで合わせると 2 だん大きくなる、はちみつ。まん中を避けて置くと、ねらって使う人が得をする ----
        new() { orders = new[] { (5, 1) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 14, star3 = 7, star2 = 10,
            honey = new[] { (0f, 4.5f) }, tip = Tip.Honey, // 最初の高さのまま投げると、ここに落ちる
            cat = 1, wish = "はちみつに とめて\nおなじのを\nぶつけるにゃ！" },
        new() { orders = new[] { (4, 2), (5, 1) }, bag = new[] { 1, 1, 2, 2, 3, 3 }, throws = 22, star3 = 13, star2 = 17,
            honey = new[] { (-1.1f, 4.4f), (1.1f, 4.4f) }, tip = Tip.Honey,
            cat = 2, wish = "みぎと ひだりに\nひとつずつ\nおくと いいにゃ" },
        // 箱の前のはちみつで合わせると、箱が開く
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 28, star3 = 12, star2 = 18,
            boxes = new[] { (6, 1, 0f, 6.0f) }, honey = new[] { (-1.0f, 4.7f), (1.0f, 4.7f) }, tip = Tip.Box,
            cat = 0, wish = "はちみつの うえで\nくっつけて\n箱を あけるにゃ！" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 1, 2, 2, 3, 3, 4, 4 }, throws = 26, star3 = 11, star2 = 14,
            honey = new[] { (0f, 3.4f), (-1.25f, 5.2f), (1.25f, 5.2f) }, tip = Tip.Honey,
            cat = 1, wish = "はちみつ 3つ！\nどこに\nなげるにゃ？" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 32, star3 = 15, star2 = 18,
            puddings = new[] { (2, 0f, 4.8f) }, honey = new[] { (-1.3f, 4.4f), (1.3f, 4.4f) }, tip = Tip.Pudding,
            cat = 2, wish = "プリンに はちみつ！\nぜったい\nおいしいにゃ〜" },
        new() { orders = new[] { (5, 1), (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 36, star3 = 12, star2 = 19,
            boxes = new[] { (6, 2, -1.2f, 5.8f), (4, 1, 1.2f, 5.8f) }, honey = new[] { (-0.95f, 4.3f), (0.95f, 4.3f) }, tip = Tip.Ribbon,
            cat = 0, wish = "リボンの箱の まえは\nはちみつで\nべたべたにゃ！" },
        // ねずみが前を走り、その奥にはちみつ
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 2, 3, 3, 4, 4 }, throws = 30, star3 = 13, star2 = 20,
            honey = new[] { (-1.1f, 4.8f), (1.1f, 4.8f) }, mice = new[] { (1.5f, 3.2f) }, tip = Tip.Jump,
            cat = 1, wish = "ねずみも はちみつ\nだいすき\nなんだにゃ！" },
        new() { orders = new[] { (6, 1), (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 30, star3 = 18, star2 = 23,
            honey = new[] { (-1.3f, 3.6f), (0f, 4.6f), (1.3f, 5.6f) }, tip = Tip.Honey,
            cat = 2, wish = "ハチさんに\nおれいの ケーキを\nあげたいにゃ" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 3, 4, 4, 5, 5 }, throws = 38, star3 = 20, star2 = 24,
            boxes = new[] { (7, 2, 0f, 6.4f) }, honey = new[] { (0f, 3.4f), (-1.3f, 4.8f), (1.3f, 4.8f) }, tip = Tip.Ribbon,
            cat = 0, wish = "はちみつ たっぷりの\n2だんケーキで\nおいわいにゃ！" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 42, star3 = 21, star2 = 28,
            boxes = new[] { (10, 1, 0f, 7.0f), (7, 1, 1.25f, 5.6f) }, honey = new[] { (-1.15f, 4.4f) }, tip = Tip.Honey, party = true,
            cat = 1, wish = "もりの みんなと\nはちみつ\nパーティーにゃ！" },

        // ---- 41〜50: 乗ったお菓子が回る、くるくるお皿。そこで合わせると、投げる数が 1 つ増える ----
        new() { orders = new[] { (5, 1) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 14, star3 = 5, star2 = 9,
            plates = new[] { (0f, 4.6f) }, tip = Tip.Plate,
            cat = 2, wish = "くるくる お皿に\nのせて\nみるにゃ！" },
        new() { orders = new[] { (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 20, star3 = 11, star2 = 16,
            plates = new[] { (0f, 4.2f) }, tip = Tip.Plate,
            cat = 0, wish = "メリーゴーランド\nみたい！\nミルクも のるにゃ" },
        // となりの箱は、お皿の上で合わせても開く
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 2, 3, 3, 4, 4 }, throws = 24, star3 = 12, star2 = 16,
            boxes = new[] { (6, 1, 0f, 6.6f) }, plates = new[] { (0f, 4.6f) }, tip = Tip.Box,
            cat = 1, wish = "まわりながら\n箱も\nあくのかにゃ？" },
        new() { orders = new[] { (5, 2), (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 28, star3 = 9, star2 = 14,
            plates = new[] { (-1.15f, 4.2f), (1.15f, 5.4f) }, tip = Tip.Plate,
            cat = 2, wish = "お皿が 2まい！\nめが\nまわるにゃ〜" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 27, star3 = 18, star2 = 21,
            puddings = new[] { (2, -1.5f, 5.8f), (2, 1.5f, 5.8f) }, plates = new[] { (0f, 4.4f) }, tip = Tip.Pudding,
            cat = 0, wish = "プリンの まえで\nくるくる\nおどるにゃ！" },
        new() { orders = new[] { (7, 2) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 19, star3 = 13, star2 = 15,
            honey = new[] { (-1.3f, 3.6f), (1.3f, 3.6f) }, plates = new[] { (0f, 5.4f) }, tip = Tip.Honey,
            cat = 1, wish = "はちみつも お皿も\nぜんぶ\nつかうにゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 2, 3, 3, 4, 4 }, throws = 26, star3 = 11, star2 = 16,
            honey = new[] { (-1.4f, 3.4f) }, plates = new[] { (0f, 4.6f) }, mice = new[] { (1.5f, 6.4f) }, tip = Tip.Plate,
            cat = 2, wish = "ねずみも\nまわるのが\nすきみたいにゃ" },
        new() { orders = new[] { (6, 1), (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5, 5 }, throws = 29, star3 = 15, star2 = 18,
            boxes = new[] { (6, 2, 1.3f, 5.8f) }, plates = new[] { (-1.0f, 4.4f) }, tip = Tip.Ribbon,
            cat = 0, wish = "ゆきの ひは\nあったかい へやで\nケーキにゃ！" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 3, 4, 4, 5, 5 }, throws = 20, star3 = 9, star2 = 14,
            boxes = new[] { (8, 2, 0f, 6.8f) }, plates = new[] { (-1.15f, 4.6f), (1.15f, 4.6f) }, tip = Tip.Ribbon,
            cat = 1, wish = "ゆきだるまより\n大きな ケーキが\nいいにゃ！" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 40, star3 = 23, star2 = 30,
            boxes = new[] { (10, 1, 0f, 7.0f) }, honey = new[] { (-1.15f, 4.4f) }, plates = new[] { (1.1f, 4.6f) }, tip = Tip.Plate, party = true,
            cat = 2, wish = "ゆきの よるの\nメリーゴーランド\nパーティーにゃ！" },
    };
}

/// <summary>ステージごとの星、エンドレスの最高点、アイテム。自動テストでは保存せず、終わるまで覚えておくだけにする（遊んでいる人の記録を汚さないため）</summary>
public static class Progress
{
    public static int Stars(int stage) => Load($"stars_{stage}");
    public static int Best => Load("best_endless");
    /// <summary>ステージごとの記録の合計。ステージ選択のページが開く条件に使う</summary>
    public static int TotalStars
    {
        get
        {
            int sum = 0;
            for (int i = 1; i <= Stages.All.Length; i++) sum += Stars(i);
            return sum;
        }
    }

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
