using System.Linq;
using UnityEngine;

/// <summary>
/// 猫たちの短いお話。おねだりで届けた数がふえ、仲良しのハートがたまると、1 ぴきにつき 3 話まで開く。全部読むと、3 びきそろった最後のお話が開く。
/// 場面の絵は Resources/Stories（ArtSource/scripts/render_stories.py → generate_story_pictures.py）。読む画面は StoryBook、本だなは StoryShelf。
/// 1 行は全角 15 字くらい、3 行まで。文字はシーンの組み立てのときに日本語フォントへ自動で入る。
/// </summary>
public static class Stories
{
    /// <summary>話す人: 猫の番号（Stages.CatNames の順）、語り、みんないっしょに</summary>
    public const int Milk = 0, Caramel = 1, Cookie = 2, Teller = -1, Everyone = 3;

    /// <summary>場面に出すもの。1〜11 はお菓子のティア</summary>
    public const int Rainbow = 12, Mouse = 13, Plate = 14;

    /// <summary>出すものの動き</summary>
    public enum Act
    {
        Stay,
        Toss,  // ぽいっと飛んでくる
        Flat,  // ぺちゃんこ
        Lie,   // たおれている
        Wind,  // ゼンマイを巻かれて、ふるえる
        Run,   // 走りまわる
    }

    public enum Fx { None, Ding, Suzu, Growl, Shooting, Lights, Love, Hops }

    public class Page
    {
        public readonly int who;
        /// <summary>左から並ぶもの。「0s」= ミルクが しょんぼり、「*」= prop。w 待つ / b 目をとじる / h うれしい / e 食べる / s しょんぼり / a わくわく</summary>
        public readonly string cast;
        public readonly string text;
        public int prop;
        public float size = 210f;
        public Act act;
        public Fx fx;
        /// <summary>あかりが消えている</summary>
        public bool dark;

        public Page(int who, string cast, string text)
        {
            this.who = who;
            this.cast = cast;
            this.text = text;
        }
    }

    public class Story
    {
        /// <summary>主役の猫。Everyone = 最後のお話</summary>
        public int cat;
        public string name, scene;
        /// <summary>開くのに要る、仲良しのハートの数</summary>
        public int hearts;
        public Page[] pages;
    }

    public static readonly Story[] All =
    {
        // ---- ミルク: 雨の夜の であい → はじめてのケーキ → こんどは だれかのために ----
        new()
        {
            cat = Milk, hearts = 1, scene = "Street", name = "雨の日の であい",
            pages = new Page[]
            {
                new(Teller, "0s", "雨が ざあざあ ふる 夜。\n小さな 白い ねこが、\nひとりで 歩いていました。"),
                new(Milk, "0s", "さむいにゃ…\nおなかも すいたにゃ…"),
                new(Teller, "0w", "ふと 見あげると、\nまどに あたたかい あかり。"),
                new(Milk, "0a", "わあ…！\nいちごの においが\nするにゃ！"),
                new(Teller, "0a *", "そのとき、ぽいっ！\nお菓子が ひとつ、\nとんできました。") { prop = 8, act = Act.Toss },
                new(Milk, "0e", "もぐもぐ…\nあまくて あったかいにゃ！"),
                new(Milk, "0h", "きめたにゃ！\nきょうから ここが\nミルクの おうちにゃ！") { fx = Fx.Love },
                new(Teller, "0a", "お菓子を なげてくれたのは、\nだれだったのかな？"),
            },
        },
        new()
        {
            cat = Milk, hearts = 3, scene = "Kitchen", name = "はじめての ケーキ",
            pages = new Page[]
            {
                new(Milk, "0h", "きょうは ミルクが\nケーキを やくにゃ！"),
                new(Teller, "0b", "こなを ぱたぱた、\nクリームを くるくる。\nおかおは もう まっ白です。"),
                new(Milk, "0a", "ミルクは もともと\nまっ白にゃ！"),
                new(Teller, "0a", "チーン！\nオーブンが なりました。\nできあがったのは…") { fx = Fx.Ding },
                new(Milk, "0s *", "ぺ、ぺちゃんこにゃ…") { prop = 10, act = Act.Flat, size = 230f },
                new(Teller, "1e 0s 2e", "そこへ ふたりが やってきて、\nぱくっと ひとくち。"),
                new(Caramel, "1h 0w 2e", "おいしいにゃ！\nおかわりにゃ！"),
                new(Cookie, "1e 0a 2h", "ミルクの やさしい\nあじが するにゃ"),
                new(Milk, "1h 0h 2h", "つぎは もっと\nふわふわに するにゃ！") { fx = Fx.Love },
            },
        },
        new()
        {
            cat = Milk, hearts = 5, scene = "Street", name = "だれかの ために",
            pages = new Page[]
            {
                new(Teller, "0w *", "また 雨の 夜が きました。\nお店の まえに、\nだれか たおれています。") { prop = Mouse, act = Act.Lie, size = 220f },
                new(Milk, "0a *", "ゼンマイの とまった\nねずみさんにゃ！") { prop = Mouse, act = Act.Lie, size = 220f },
                new(Milk, "0s *", "ひとりぼっちで…\nあの日の ミルクと\nおなじにゃ") { prop = Mouse, act = Act.Lie, size = 220f },
                new(Teller, "0w *", "ミルクは ゼンマイを\nきりきり、きりり。") { prop = Mouse, act = Act.Wind, size = 220f },
                new(Teller, "0h *", "ぴょん！\nねずみは くるっと まわって\nはしりだしました。") { prop = Mouse, act = Act.Run, size = 220f },
                new(Milk, "0h *", "よかったにゃ！\nきょうから ここが\nおうちにゃ！") { prop = Mouse, size = 220f },
                new(Milk, "0a *", "そういえば…\nあの日 お菓子を\nなげてくれたのは…") { prop = Mouse, size = 220f },
                new(Milk, "0h *", "きみ だったんだにゃ。\nありがとにゃ！") { prop = Mouse, size = 220f, fx = Fx.Love },
            },
        },

        // ---- キャラメル: くものケーキ → 夜のつまみぐい → ひとりじめ と 半分こ ----
        new()
        {
            cat = Caramel, hearts = 1, scene = "HillCloud", name = "くもの ケーキ",
            pages = new Page[]
            {
                new(Teller, "1b", "ぽかぽかの おかの 上。\nキャラメルは おひるねを\nしていました。"),
                new(Teller, "1w", "目を あけると、空に\nケーキの かたちの くもが\nうかんでいます。"),
                new(Caramel, "1a", "大きいにゃ〜！\nまてまてにゃ〜！"),
                new(Teller, "1a", "ぴょん！ ぴょん！\nどんなに とんでも\nとどきません。") { fx = Fx.Hops },
                new(Caramel, "1e", "ぱくっ！ もぐもぐ…\nくうきの あじにゃ"),
                new(Teller, "1s", "おなかが ぐう〜っと\nなりました。") { fx = Fx.Growl },
                new(Caramel, "1h", "いつか 世界で いちばん\n大きな ケーキを\n食べるにゃ！") { fx = Fx.Love },
            },
        },
        new()
        {
            cat = Caramel, hearts = 3, scene = "KitchenNight", name = "まよなかの おやつ",
            pages = new Page[]
            {
                new(Teller, "1w", "みんなが ねむった 夜。\nそろり… そろり…"),
                new(Caramel, "1a *", "ひとくちだけ…\nひとくちだけにゃ") { prop = 9, size = 250f },
                new(Teller, "1w *", "ちりん！\nくびの すずが\nなってしまいました。") { prop = 9, size = 250f, fx = Fx.Suzu },
                new(Milk, "0w 1s 2w", "キャラメル？\nなに してるにゃ？"),
                new(Caramel, "0w 1s 2w", "ご、ごめんにゃ…\nおなかが すいて\nねむれないにゃ"),
                new(Cookie, "0w 1w 2h", "じつは…\nクッキーもにゃ"),
                new(Milk, "0h 1a 2h", "ミルクもにゃ！\nみんなで 食べるにゃ！"),
                new(Teller, "0e 1e 2e", "まよなかの おやつは、\nいつもより ちょっぴり\nあまい あじが しました。"),
            },
        },
        new()
        {
            cat = Caramel, hearts = 5, scene = "HillEvening", name = "はんぶんこ",
            pages = new Page[]
            {
                new(Caramel, "1h *", "ついに 手に入れたにゃ！\n世界で いちばん\n大きな ケーキにゃ！") { prop = 11, size = 330f },
                new(Teller, "1e *", "おかの 上で、ひとりじめ。\nあーんと 大きな ひとくち。") { prop = 11, size = 330f },
                new(Caramel, "1s *", "おいしい…\nはず なのに、へんにゃ") { prop = 11, size = 330f },
                new(Teller, "1w *", "とっても しずかな 夕ぐれ。\nキャラメルは すずを\nちりんと ならしました。") { prop = 11, size = 330f, fx = Fx.Suzu },
                new(Teller, "0h 1a 2h", "すずの 音を きいて、\nふたりが かけてきました。") { fx = Fx.Hops },
                new(Caramel, "0a 1h 2a", "はんぶんこ…\nじゃなくて、\n3つに わけるにゃ！"),
                new(Teller, "0e 1e 2e", "ケーキは 小さくなったのに、\nさっきより ずっと\nおいしい あじが しました。") { fx = Fx.Love },
            },
        },

        // ---- クッキー: にじのかけら → いえないことば → ひみつのおねがい ----
        new()
        {
            cat = Cookie, hearts = 1, scene = "HillRainbow", name = "にじの かけら",
            pages = new Page[]
            {
                new(Teller, "2w", "雨あがりの 空に、\n大きな にじが\nかかりました。"),
                new(Cookie, "2a", "にじって どんな\nあじかにゃ？"),
                new(Teller, "2w", "にじの はしっこを さがして\nてくてく、てくてく。") { fx = Fx.Hops },
                new(Cookie, "2s", "いくら 歩いても\nとどかないにゃ…"),
                new(Teller, "2w *", "そのとき、足もとに ころん。\nなにか おちてきました。") { prop = Rainbow, act = Act.Toss, size = 180f },
                new(Cookie, "2h *", "にじいろの マカロン！\nにじの かけらにゃ！") { prop = Rainbow, size = 180f },
                new(Cookie, "2h *", "だいじに しまっておいて、\nだいすきな きみに\nあげるにゃ！") { prop = Rainbow, size = 180f, fx = Fx.Love },
            },
        },
        new()
        {
            cat = Cookie, hearts = 3, scene = "KitchenEvening", name = "いえない ことば",
            pages = new Page[]
            {
                new(Teller, "2w", "クッキーには、なかなか\nいえない ことばが\nありました。"),
                new(Cookie, "0w 2a 1w", "あ、あのね…"),
                new(Caramel, "0w 2s 1a", "どうしたにゃ？"),
                new(Cookie, "0w 2s 1w", "な、なんでもないにゃ…"),
                new(Teller, "2b", "そこで クッキーは、\nおさらに チョコで\nことばを かきました。"),
                new(Teller, "2w *", "「いつも ありがとう」") { prop = Plate, size = 270f },
                new(Milk, "0h 2a 1h", "クッキー！\nこちらこそ\nありがとにゃ！") { fx = Fx.Love },
                new(Cookie, "0h 2h 1h", "えへへ…\nやっと いえたにゃ"),
            },
        },
        new()
        {
            cat = Cookie, hearts = 5, scene = "HillNight", name = "星への おねがい",
            pages = new Page[]
            {
                new(Teller, "0w 2w 1w", "星の きれいな 夜。\n3びきは おかの 上に\nのぼりました。"),
                new(Teller, "0a 2a 1a", "あっ！ ながれ星！") { fx = Fx.Shooting },
                new(Milk, "0h 2w 1w", "いちごが いっぱい\n食べられますように！"),
                new(Caramel, "0w 2w 1h", "ケーキが もっと\n大きく なりますように！"),
                new(Caramel, "0a 2w 1a", "クッキーは なにを\nおねがいしたにゃ？"),
                new(Cookie, "0w 2h 1w", "…ひみつにゃ"),
                new(Teller, "0b 2b 1b", "あしたも、あさっても、\nずっと みんなと\nいっしょに いられますように。") { fx = Fx.Shooting },
            },
        },

        // ---- 最後: 3 びきから、遊んでくれる「きみ」へ ----
        new()
        {
            cat = Everyone, scene = "Party", name = "きみへの おくりもの",
            pages = new Page[]
            {
                new(Teller, "0w 1w 2w", "まっくらな お店で、\nだれかが ひそひそ。") { dark = true },
                new(Milk, "0w 1w 2w", "いちごは のせたにゃ？") { dark = true },
                new(Caramel, "0w 1e 2w", "つまみぐいは…\nちょっとだけにゃ") { dark = true },
                new(Cookie, "0w 1w 2a", "しーっ！ きたにゃ！") { dark = true },
                new(Everyone, "0h 1h 2h", "いつも お菓子を\nありがとにゃ〜！") { fx = Fx.Lights },
                new(Teller, "0h 1h 2h", "雨の 日の であいも、\nはんぶんこの ケーキも、\nひみつの おねがいも。"),
                new(Teller, "0w 1w 2w", "ぜんぶ、きみが お菓子を\nぽいっと なげてくれた\nおかげでした。"),
                new(Everyone, "0h 1h 2h", "これからも ずっと\nいっしょにゃ！") { fx = Fx.Lights },
            },
        },
    };

    // ---- 画面のことば ----
    public const string Short = "おはなし", Pick = "どの おはなしを よむにゃ？", Left = "あと", End = "おしまい",
        More = "あと {0}こ とどけると よめるにゃ！", Locked = "ぜんぶの おはなしを よむと ひらくにゃ！",
        Next = "つづきも よめるにゃ！", Later = "もっと なかよくなると\nつづきが よめるにゃ！", Others = "ほかの おはなしも\nよんでほしいにゃ！",
        Last = "さいごの おはなしが\nひらいたにゃ！", Bye = "また あそびに きてにゃ！", Together = "3びきの おはなし";
    public static string Of(int cat) => cat == Everyone ? Together : $"{Stages.CatNames[cat]}の おはなし";
    /// <summary>その猫の何話めか（1〜）。最後のお話は 0</summary>
    public static int Number(int index) => All[index].cat == Everyone ? 0 : All.Take(index + 1).Count(s => s.cat == All[index].cat);
    public static string Heading(int index) => Number(index) is > 0 and var n ? $"だい{n}わ" : "とくべつな おはなし";
    public static string AllWords => string.Concat(All.Select(s => s.name + string.Concat(s.pages.Select(p => p.text)))) + Short + Pick + Left + End + More + Locked + Next + Later + Others + Last + Bye + Together + Of(0) + Heading(0) + Heading(All.Length - 1) + "こ";

    // ---- 記録 ----
    public static bool IsRead(int index) => Progress.Load($"story_{index}") > 0;
    public static void SetRead(int index) => Progress.Save($"story_{index}", 1);
    /// <summary>あと何こ届けると開くか（開いていれば 0 以下）</summary>
    public static int ToOpen(int index) => PartnerMode.Need(All[index].hearts) - PartnerMode.Bond(All[index].cat);
    public static bool IsOpen(int index) => All[index].cat == Everyone ? All.Select((s, i) => s.cat == Everyone || IsRead(i)).All(b => b) : ToOpen(index) <= 0;
    public static bool IsNew(int index) => IsOpen(index) && !IsRead(index);

    /// <summary>まだ読んでいないお話がある。自動テストでは、調べるときだけ</summary>
    public static bool News => Asking && Enumerable.Range(0, All.Length).Any(IsNew);
    public static bool Asking => Announce || !Application.isBatchMode;
    public static bool Announce;

    /// <summary>この猫の、届けた数が before から今の数になって開いたお話（なければ -1）</summary>
    public static int JustOpened(int cat, int before)
    {
        for (int i = 0; i < All.Length; i++)
            if (All[i].cat == cat && IsNew(i) && PartnerMode.Need(All[i].hearts) > before) return i;
        return -1;
    }

    public static Texture2D Picture(Story story) => Resources.Load<Texture2D>("Stories/" + story.scene);
}
