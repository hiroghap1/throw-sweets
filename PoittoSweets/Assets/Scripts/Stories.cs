using System.Linq;
using UnityEngine;

/// <summary>
/// 猫たちの短いお話。おねだりで届けた数がふえ、仲良しのハートがたまると、1 ぴきにつき 3 話まで開く。全部読むと、3 びきそろった最後のお話が開く。
/// 場面の絵は Resources/Stories（ArtSource/scripts/render_stories.py → generate_story_pictures.py）。読む画面は StoryBook、本だなは StoryShelf。
/// 1 行は全角 15 字くらい、3 行まで。文字はシーンの組み立てのときに日本語フォントへ自動で入る。
/// </summary>
public static class Stories
{
    /// <summary>話す人: 猫の番号（Stages.CatNames の順）、語り、みんないっしょに、窓の外の子猫</summary>
    public const int Milk = 0, Caramel = 1, Cookie = 2, Teller = -1, Everyone = 3, Cocoa = 4;

    /// <summary>3 びきのお話がそろうと開く最後のお話と、「チョコの箱」でもらうお話（記録の番号を変えないよう、新しいお話は後ろに足す）</summary>
    public const int Final = 9, Secret = 10;

    /// <summary>場面に出すもの。1〜11 はお菓子のティア</summary>
    public const int Rainbow = 12, Mouse = 13, Plate = 14, Choco = 15, Box = 16;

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
        /// <summary>窓の外から、子猫のココアがのぞいている</summary>
        public bool peek;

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
            cat = Milk, hearts = 1, scene = "Street", name = "雨の日の出会い",
            pages = new Page[]
            {
                new(Teller, "0s", "雨がざあざあ降る夜。\n小さな白い猫が、\nひとりで歩いていました。"),
                new(Milk, "0s", "寒いにゃ…\nおなかもすいたにゃ…"),
                new(Teller, "0w", "ふと見上げると、\n窓にあたたかい明かり。"),
                new(Milk, "0a", "わあ…！\nいちごのにおいが\nするにゃ！"),
                new(Teller, "0a *", "そのとき、ぽいっ！\nお菓子がひとつ、\n飛んできました。") { prop = 8, act = Act.Toss },
                new(Milk, "0e", "もぐもぐ…\n甘くてあったかいにゃ！"),
                new(Milk, "0h", "決めたにゃ！\n今日からここが\nミルクのおうちにゃ！") { fx = Fx.Love },
                new(Teller, "0a", "お菓子を投げてくれたのは、\n誰だったのでしょう？"),
            },
        },
        new()
        {
            cat = Milk, hearts = 3, scene = "Kitchen", name = "はじめてのケーキ",
            pages = new Page[]
            {
                new(Milk, "0h", "今日はミルクが\nケーキを焼くにゃ！"),
                new(Teller, "0b", "粉をぱたぱた、\nクリームをくるくる。\n顔はもう真っ白です。"),
                new(Milk, "0a", "ミルクはもともと\n真っ白にゃ！"),
                new(Teller, "0a", "チーン！\nオーブンが鳴りました。\nできあがったのは…") { fx = Fx.Ding },
                new(Milk, "0s *", "ぺ、ぺちゃんこにゃ…") { prop = 10, act = Act.Flat, size = 230f },
                new(Teller, "1e 0s 2e", "そこへふたりがやってきて、\nぱくっとひと口。"),
                new(Caramel, "1h 0w 2e", "おいしいにゃ！\nおかわりにゃ！"),
                new(Cookie, "1e 0a 2h", "ミルクらしい、\nやさしい味がするにゃ"),
                new(Milk, "1h 0h 2h", "次はもっと\nふわふわにするにゃ！") { fx = Fx.Love },
            },
        },
        new()
        {
            cat = Milk, hearts = 5, scene = "Street", name = "誰かのために",
            pages = new Page[]
            {
                new(Teller, "0w *", "また雨の夜が来ました。\nお店の前に、\n誰か倒れています。") { prop = Mouse, act = Act.Lie, size = 220f },
                new(Milk, "0a *", "ゼンマイの止まった\nねずみさんにゃ！") { prop = Mouse, act = Act.Lie, size = 220f },
                new(Milk, "0s *", "ひとりぼっちで…\nあの日のミルクと\n同じにゃ") { prop = Mouse, act = Act.Lie, size = 220f },
                new(Teller, "0w *", "ミルクはゼンマイを\nきりきり、きりり。") { prop = Mouse, act = Act.Wind, size = 220f },
                new(Teller, "0h *", "ぴょん！\nねずみはくるっと回って\n走り出しました。") { prop = Mouse, act = Act.Run, size = 220f },
                new(Milk, "0h *", "よかったにゃ！\n今日からここが\nおうちにゃ！") { prop = Mouse, size = 220f },
                new(Milk, "0a *", "そういえば…\nあの日お菓子を\n投げてくれたのは…") { prop = Mouse, size = 220f },
                new(Milk, "0h *", "きみだったんだにゃ。\nありがとにゃ！") { prop = Mouse, size = 220f, fx = Fx.Love },
            },
        },

        // ---- キャラメル: くものケーキ → 夜のつまみぐい → ひとりじめ と 半分こ ----
        new()
        {
            cat = Caramel, hearts = 1, scene = "HillCloud", name = "雲のケーキ",
            pages = new Page[]
            {
                new(Teller, "1b", "ぽかぽかの丘の上。\nキャラメルは昼寝を\nしていました。"),
                new(Teller, "1w", "目を開けると、空に\nケーキの形の雲が\n浮かんでいます。"),
                new(Caramel, "1a", "大きいにゃ〜！\n待て待てにゃ〜！"),
                new(Teller, "1a", "ぴょん！ ぴょん！\nどんなに跳んでも\n届きません。") { fx = Fx.Hops },
                new(Caramel, "1e", "ぱくっ！ もぐもぐ…\n空気の味にゃ"),
                new(Teller, "1s", "おなかがぐう〜っと\n鳴りました。") { fx = Fx.Growl },
                new(Caramel, "1h", "いつか世界でいちばん\n大きなケーキを\n食べるにゃ！") { fx = Fx.Love },
            },
        },
        new()
        {
            cat = Caramel, hearts = 3, scene = "KitchenNight", name = "真夜中のおやつ",
            pages = new Page[]
            {
                new(Teller, "1w", "みんなが眠った夜。\nそろり…そろり…"),
                new(Caramel, "1a *", "ひと口だけ…\nひと口だけにゃ") { prop = 9, size = 250f },
                new(Teller, "1w *", "ちりん！\n首の鈴が\n鳴ってしまいました。") { prop = 9, size = 250f, fx = Fx.Suzu },
                new(Milk, "0w 1s 2w", "キャラメル？\n何してるにゃ？"),
                new(Caramel, "0w 1s 2w", "ご、ごめんにゃ…\nおなかがすいて\n眠れないにゃ"),
                new(Cookie, "0w 1w 2h", "じつは…\nクッキーもにゃ"),
                new(Milk, "0h 1a 2h", "ミルクもにゃ！\nみんなで食べるにゃ！"),
                new(Teller, "0e 1e 2e", "真夜中のおやつは、\nいつもよりちょっぴり\n甘い味がしました。"),
            },
        },
        new()
        {
            cat = Caramel, hearts = 5, scene = "HillEvening", name = "はんぶんこ",
            pages = new Page[]
            {
                new(Caramel, "1h *", "ついに手に入れたにゃ！\n世界でいちばん\n大きなケーキにゃ！") { prop = 11, size = 330f },
                new(Teller, "1e *", "丘の上で、ひとりじめ。\nあーんと大きなひと口。") { prop = 11, size = 330f },
                new(Caramel, "1s *", "おいしい…\nはずなのに、変にゃ") { prop = 11, size = 330f },
                new(Teller, "1w *", "とても静かな夕暮れ。\nキャラメルは鈴を\nちりんと鳴らしました。") { prop = 11, size = 330f, fx = Fx.Suzu },
                new(Teller, "0h 1a 2h", "鈴の音を聞いて、\nふたりが駆けてきました。") { fx = Fx.Hops },
                new(Caramel, "0a 1h 2a", "はんぶんこ…\nじゃなくて、\n3つに分けるにゃ！"),
                new(Teller, "0e 1e 2e", "ケーキは小さくなったのに、\nさっきよりずっと\nおいしい味がしました。") { fx = Fx.Love },
            },
        },

        // ---- クッキー: にじのかけら → いえないことば → ひみつのおねがい ----
        new()
        {
            cat = Cookie, hearts = 1, scene = "HillRainbow", name = "虹のかけら",
            pages = new Page[]
            {
                new(Teller, "2w", "雨上がりの空に、\n大きな虹が\nかかりました。"),
                new(Cookie, "2a", "虹って、どんな\n味かにゃ？"),
                new(Teller, "2w", "虹の端を探して\nてくてく、てくてく。") { fx = Fx.Hops },
                new(Cookie, "2s", "いくら歩いても\n届かないにゃ…"),
                new(Teller, "2w *", "そのとき、足もとにころん。\n何か落ちてきました。") { prop = Rainbow, act = Act.Toss, size = 180f },
                new(Cookie, "2h *", "虹色のマカロン！\n虹のかけらにゃ！") { prop = Rainbow, size = 180f },
                new(Cookie, "2h *", "大事にしまっておいて、\n大好きなきみに\nあげるにゃ！") { prop = Rainbow, size = 180f, fx = Fx.Love },
            },
        },
        new()
        {
            cat = Cookie, hearts = 3, scene = "KitchenEvening", name = "言えない言葉",
            pages = new Page[]
            {
                new(Teller, "2w", "クッキーには、なかなか\n言えない言葉が\nありました。"),
                new(Cookie, "0w 2a 1w", "あ、あのね…"),
                new(Caramel, "0w 2s 1a", "どうしたにゃ？"),
                new(Cookie, "0w 2s 1w", "な、なんでもないにゃ…"),
                new(Teller, "2b", "そこでクッキーは、\nお皿にチョコで\n言葉を書きました。"),
                new(Teller, "2w *", "「いつもありがとう」") { prop = Plate, size = 270f },
                new(Milk, "0h 2a 1h", "クッキー！\nこちらこそ\nありがとにゃ！") { fx = Fx.Love },
                new(Cookie, "0h 2h 1h", "えへへ…\nやっと言えたにゃ"),
            },
        },
        new()
        {
            cat = Cookie, hearts = 5, scene = "HillNight", name = "星へのお願い",
            pages = new Page[]
            {
                new(Teller, "0w 2w 1w", "星のきれいな夜。\n3匹は丘の上に\nのぼりました。"),
                new(Teller, "0a 2a 1a", "あっ！ 流れ星！") { fx = Fx.Shooting },
                new(Milk, "0h 2w 1w", "いちごがいっぱい\n食べられますように！"),
                new(Caramel, "0w 2w 1h", "ケーキがもっと\n大きくなりますように！"),
                new(Caramel, "0a 2w 1a", "クッキーは何を\nお願いしたにゃ？"),
                new(Cookie, "0w 2h 1w", "…ひみつにゃ"),
                new(Teller, "0b 2b 1b", "明日も、あさっても、\nずっとみんなと\n一緒にいられますように。") { fx = Fx.Shooting },
            },
        },

        // ---- 最後: 3 びきから、遊んでくれる「きみ」へ ----
        new()
        {
            cat = Everyone, scene = "Party", name = "きみへの贈りもの",
            pages = new Page[]
            {
                new(Teller, "0w 1w 2w", "真っ暗なお店で、\n誰かがひそひそ。") { dark = true },
                new(Milk, "0w 1w 2w", "いちごはのせたにゃ？") { dark = true },
                new(Caramel, "0w 1e 2w", "つまみ食いは…\nちょっとだけにゃ") { dark = true },
                new(Cookie, "0w 1w 2a", "しーっ！ 来たにゃ！") { dark = true },
                new(Everyone, "0h 1h 2h", "いつもお菓子を\nありがとにゃ〜！") { fx = Fx.Lights },
                new(Teller, "0h 1h 2h", "雨の日の出会いも、\nはんぶんこのケーキも、\nひみつのお願いも。"),
                new(Teller, "0w 1w 2w", "ぜんぶ、きみがお菓子を\nぽいっと投げてくれた\nおかげでした。"),
                new(Everyone, "0h 1h 2h", "これからもずっと\n一緒にゃ！") { fx = Fx.Lights },
            },
        },

        // ---- バレンタイン: 「チョコの箱」でもらうお話。最後に、茶色い子猫のココアが顔を出す ----
        new()
        {
            cat = Everyone, scene = "KitchenHeart", name = "3匹のないしょ",
            pages = new Page[]
            {
                new(Teller, "0b *", "バレンタインの夕方。\nミルクがこっそり、\nチョコを作っています。") { prop = Choco },
                new(Milk, "0a *", "ふたりには\nないしょにゃ…！") { prop = Choco },
                new(Teller, "1w *", "ミルクが帰ると、\nキャラメルがそーっと\nやってきました。") { prop = Choco },
                new(Caramel, "1e *", "味見は…\n3回だけにゃ") { prop = Choco },
                new(Teller, "2w *", "その次は、クッキー。\nリボンをきゅっと\n結びます。") { prop = Box, size = 230f },
                new(Cookie, "2a *", "…誰にも\n見られてないにゃ？") { prop = Box, size = 230f },
                new(Teller, "0a 1a 2a", "「はい、これ！」\n3匹は同時に\n箱を差し出しました。") { fx = Fx.Hops },
                new(Everyone, "0h 1h 2h", "みんなも\n作ってたのにゃ！？") { fx = Fx.Love },
                new(Teller, "0e 1e 2e", "はんぶんこの、\nそのまたはんぶんこ。\n3匹分の味がします。"),
                new(Teller, "0a 1a 2a", "…おや？\n窓の外から、誰かが\nのぞいています。") { peek = true, fx = Fx.Suzu },
                new(Cocoa, "0a 1a 2a", "ココアも…\nもらっていいにゃ？") { peek = true },
                new(Everyone, "0h 1h 2h", "もちろんにゃ！\n一緒に食べるにゃ！") { peek = true, fx = Fx.Love },
            },
        },
    };

    // ---- 画面のことば ----
    public const string Short = "お話", Pick = "どのお話を読むにゃ？", Left = "あと", End = "おしまい",
        More = "あと{0}個届けると読めるにゃ！", Locked = "ぜんぶのお話を読むと開くにゃ！",
        Next = "続きも読めるにゃ！", Later = "もっと仲良くなると\n続きが読めるにゃ！", Others = "ほかのお話も\n読んでほしいにゃ！",
        Last = "最後のお話が\n開いたにゃ！", Bye = "また遊びに来てにゃ！", Together = "3匹のお話", CocoaName = "ココア", SecretBye = "ココアのお話は\nまた今度にゃ！", FromBox = "チョコの箱でもらえるお話にゃ！";
    public static string Of(int cat) => cat == Everyone ? Together : $"{Stages.CatNames[cat]}のお話";
    /// <summary>その猫の何話めか（1〜）。最後のお話は 0</summary>
    public static int Number(int index) => All[index].cat == Everyone ? 0 : All.Take(index + 1).Count(s => s.cat == All[index].cat);
    public static string Heading(int index) => Number(index) is > 0 and var n ? $"第{n}話" : "特別なお話";
    public static string AllWords => string.Concat(All.Select(s => s.name + string.Concat(s.pages.Select(p => p.text)))) + Short + Pick + Left + End + More + Locked + Next + Later + Others + Last + Bye + Together + Of(0) + Heading(0) + Heading(Final) + CocoaName + SecretBye + FromBox + "個";

    // ---- 記録 ----
    public static bool IsRead(int index) => Progress.Load($"story_{index}") > 0;
    public static void SetRead(int index) => Progress.Save($"story_{index}", 1);
    /// <summary>あと何こ届けると開くか（開いていれば 0 以下）</summary>
    public static int ToOpen(int index) => PartnerMode.Need(All[index].hearts) - PartnerMode.Bond(All[index].cat);
    public static bool IsOpen(int index) => index switch
    {
        Final => All.Select((s, i) => s.cat == Everyone || IsRead(i)).All(b => b),
        Secret => Valentine.Has(Valentine.Reward.Story),
        _ => ToOpen(index) <= 0,
    };
    /// <summary>本だなに出すか。チョコの箱のお話は、期間のほかは、もらった人にだけ見せる</summary>
    public static bool IsVisible(int index) => index != Secret || IsOpen(index) || Valentine.On;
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
