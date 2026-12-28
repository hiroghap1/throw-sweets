using System;
using System.Linq;

/// <summary>
/// 日替わりの「今日のおやつ」。曜日ごとにテーマがあり、4 週間で一巡する（28 日は同じ内容にならない）。
/// その日にはじめてクリアすると、プレゼントが 1 つ開く。だれの端末でも、同じ日なら同じ内容。
/// 記念日は、題と猫のことばだけを取り替える。バレンタインの週と猫の日（2027 年）は、中身も特別（Special）。投げる数と星の基準は BalanceSim の -simDaily で測って決める。
/// ここの文字は、シーンの組み立てのときに日本語フォントへ自動で入る。
/// </summary>
public static class DailyMenu
{
    public const string Title = "今日のおやつ", GiftNote = "クリアするとプレゼント！", DoneNote = "プレゼントはもらったにゃ！",
        Again = "タイトルへ", Tomorrow = "明日は", Bye = "明日も待ってるにゃ！";

    /// <summary>月曜から日曜</summary>
    public static readonly string[] Themes = { "いちごの日", "プレゼントの日", "プリンの日", "チョコの日", "かけっこの日", "虹色の日", "パーティーの日" };

    private static readonly (int month, int day, string name, string wish)[] Holidays =
    {
        (1, 1, "お正月", "あけまして\nおめでとうにゃ！\n今年もよろしく"),
        (2, 14, "バレンタイン", "大好きなきみと\n甘いおやつを\n食べたいにゃ！"),
        (2, 22, "猫の日", "にゃん！ にゃん！\nにゃーん！\n猫の日にゃ！"),
        (3, 3, "ひな祭り", "ひな祭りにゃ！\nかわいいおやつで\nお祝いにゃ"),
        (3, 14, "ホワイトデー", "お返しの\nおやつを\n作ってにゃ！"),
        (5, 5, "こどもの日", "ぼくたちも\nおやつも\n大きくなるにゃ！"),
        (7, 7, "七夕", "願いごとは\nおやつを\nおなかいっぱい！"),
        (10, 31, "ハロウィン", "おやつを\nくれなきゃ\nいたずらにゃ！"),
        (12, 24, "クリスマスイブ", "今夜は\nサンタさんが\n来るにゃ〜！"),
        (12, 25, "クリスマス", "メリー\nクリスマス\nにゃ！"),
        (12, 31, "大みそか", "今年もいっぱい\n遊んでくれて\nありがとうにゃ！"),
    };

    private static readonly DateTime First = new(2024, 1, 1); // 月曜日

    /// <summary>その日が、2024 年 1 月 1 日から何日めか</summary>
    public static int DayOf(int year, int month, int day) => (new DateTime(year, month, day) - First).Days;

    /// <summary>日付のかわりに使う日（自動テスト用。-1 = 使わない）</summary>
    public static int Forced = -1;
    /// <summary>きょうが、2024 年 1 月 1 日から何日めか</summary>
    public static int Today => Forced >= 0 ? Forced : (DateTime.Now.Date - First).Days;
    /// <summary>いま遊んでいる日。遊んでいる途中で日付が変わっても、中身が入れ替わらないように覚えておく</summary>
    public static int Playing { get; private set; }
    public static void Begin() => Playing = Today;

    public static Stages.Stage Stage(int day) => SpecialOf(day) ?? All[day % All.Length];
    public static string Name(int day) => Holiday(day).name ?? (SpecialOf(day) != null ? ChocoWeek : Themes[day % 7]);
    public static string Wish(int day) => SpecialOf(day)?.wish ?? Holiday(day).wish ?? Stage(day).wish;

    /// <summary>バレンタインの週（2027 年 2 月 8 日〜 14 日）と、猫の日（22 日）</summary>
#if POITTO_VALENTINE
    public static readonly int WeekFirst = DayOf(2026, 12, 29), CatDay = WeekFirst + 7; // 実機でのお試し用
#else
    public static readonly int WeekFirst = DayOf(2027, 2, 8), CatDay = DayOf(2027, 2, 22);
#endif
    public const string ChocoWeek = "チョコ週間";
    private static Stages.Stage SpecialOf(int day) => day >= WeekFirst && day < WeekFirst + 7 ? Special[day - WeekFirst] : day == CatDay ? Special[7] : null;

    private static (int month, int day, string name, string wish) Holiday(int day)
    {
        DateTime date = First.AddDays(day);
        return Holidays.FirstOrDefault(h => h.month == date.Month && h.day == date.Day);
    }

    /// <summary>その日のプレゼントを、もうもらったか</summary>
    public static bool Cleared(int day) => Progress.Load("daily_done", -1) == day;
    public static void SetCleared(int day) => Progress.Save("daily_done", day);

    public static string AllWords => Title + GiftNote + DoneNote + Again + Tomorrow + Bye + ChocoWeek + string.Concat(Themes) + string.Concat(Holidays.Select(h => h.name + h.wish)) + string.Concat(All.Concat(Special).Select(s => s.wish + Stages.TipText(s.tip)));

    /// <summary>バレンタインの週の月曜から日曜（注文は全部チョコのお菓子）と、猫の日（2 個ずつ = にゃんにゃん）</summary>
    public static readonly Stages.Stage[] Special =
    {
        new() { orders = new[] { (3, 3) }, bag = new[] { 1, 1, 2, 2, 2 }, throws = 15, star3 = 8, star2 = 10,
            cat = 0, wish = "チョコ週間の\nはじまりにゃ！\nまずは小さいの！" },
        new() { orders = new[] { (5, 2) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 23, star3 = 13, star2 = 15,
            boxes = new[] { (5, 1, 0f, 5.4f), (4, 1, -1.2f, 4.2f), (4, 1, 1.2f, 4.2f) }, tip = Stages.Tip.Box,
            cat = 1, wish = "箱の中から\nチョコの匂いが\nするにゃ！" },
        new() { orders = new[] { (3, 2), (5, 1) }, bag = new[] { 1, 2, 2, 3 }, throws = 28, star3 = 14, star2 = 16,
            puddings = new[] { (2, -1.1f, 4.4f), (2, 1.1f, 4.4f) }, tip = Stages.Tip.Pudding,
            cat = 2, wish = "プリンにチョコ！\n合わないわけが\nないにゃ" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 24, star3 = 10, star2 = 12,
            cat = 1, wish = "ぐるぐるチョコに\nリボンを\nかけたいにゃ" },
        new() { orders = new[] { (5, 2) }, bag = new[] { 2, 2, 3, 3, 4 }, throws = 18, star3 = 9, star2 = 11,
            mice = new[] { (1.4f, 3.8f) }, tip = Stages.Tip.Mouse,
            cat = 2, wish = "ねずみさんも\nチョコが\nほしいのかにゃ？" },
        new() { orders = new[] { (5, 1), (7, 1) }, bag = new[] { 0, 3, 3, 4, 4, 5 }, throws = 18, star3 = 10, star2 = 12, tip = Stages.Tip.Rainbow,
            cat = 0, wish = "明日は\nバレンタイン！\n急いで作るにゃ！" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 3, 4, 5, 5, 6, 6 }, throws = 33, star3 = 10, star2 = 13,
            boxes = new[] { (8, 1, 0f, 6.0f) }, tip = Stages.Tip.Box, party = true,
            cat = 1, wish = "大好きなきみと\nチョコのケーキを\n食べたいにゃ！" },
        new() { orders = new[] { (5, 2), (6, 2) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 23, star3 = 15, star2 = 17,
            cat = 2, wish = "猫の日にゃ！\n2個ずつで\nにゃん・にゃん！" },
    };

    /// <summary>1 週めの月曜から順に 28 日ぶん。bag の 0 は、虹色マカロン</summary>
    public static readonly Stages.Stage[] All =
    {
        // ---- 1 週め ----
        new() { orders = new[] { (4, 1), (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 30, star3 = 14, star2 = 19,
            cat = 0, wish = "いちごのおやつを\nふたつ\n食べたいにゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 38, star3 = 11, star2 = 19,
            boxes = new[] { (6, 1, 0f, 5.8f), (5, 1, -1.3f, 4.4f), (5, 1, 1.3f, 4.4f) }, tip = Stages.Tip.Box,
            cat = 1, wish = "プレゼントが\n3つも\n届いたにゃ！" },
        new() { orders = new[] { (5, 2) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 27, star3 = 16, star2 = 18,
            puddings = new[] { (3, -0.9f, 4.2f), (3, 0.9f, 5.4f) }, tip = Stages.Tip.Pudding,
            cat = 2, wish = "ぷるんぷるんの\nプリンが\n2個にゃ！" },
        new() { orders = new[] { (3, 2), (5, 1) }, bag = new[] { 1, 1, 2, 2, 2 }, throws = 36, star3 = 17, star2 = 24,
            cat = 2, wish = "チョコなら\nいくらでも\n入るにゃ〜" },
        new() { orders = new[] { (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 29, star3 = 15, star2 = 19,
            mice = new[] { (1.4f, 3.6f), (1.4f, 5.2f) }, tip = Stages.Tip.Mouse,
            cat = 1, wish = "ねずみと\nかけっこ！\nよーい、どん！" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 0, 3, 4, 4, 5, 5 }, throws = 24, star3 = 12, star2 = 15, tip = Stages.Tip.Rainbow,
            cat = 0, wish = "虹色マカロンが\nいっぱい\n出てくる日にゃ！" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 5, 5, 6, 6 }, throws = 27, star3 = 8, star2 = 13,
            boxes = new[] { (10, 1, 0f, 7.0f), (9, 1, 1.2f, 5.4f), (8, 1, -1.2f, 5.4f) }, tip = Stages.Tip.Box, party = true,
            cat = 1, wish = "日曜日は\nみんなで\nパーティーにゃ！" },

        // ---- 2 週め ----
        new() { orders = new[] { (6, 2) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 18, star3 = 9, star2 = 11,
            cat = 1, wish = "ふわふわの\nいちごロールを\n2本くださいにゃ" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 27, star3 = 11, star2 = 21,
            boxes = new[] { (5, 1, -1.15f, 4.6f), (5, 1, 1.15f, 4.6f), (5, 2, 0f, 6.0f) }, tip = Stages.Tip.Ribbon,
            cat = 0, wish = "リボンの箱は\n誰からの\nプレゼントかにゃ？" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 25, star3 = 14, star2 = 17,
            puddings = new[] { (2, -1.4f, 4.2f), (2, 0f, 5.2f), (2, 1.4f, 4.2f) }, tip = Stages.Tip.Jump,
            cat = 1, wish = "プリンのお山を\n飛び越えて\nほしいにゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 26, star3 = 11, star2 = 13,
            cat = 0, wish = "ぐるぐるチョコの\nロールケーキ！\n目が回るにゃ" },
        new() { orders = new[] { (4, 2) }, bag = new[] { 1, 2, 2, 3 }, throws = 15, star3 = 8, star2 = 10,
            mice = new[] { (2.2f, 4.4f) }, tip = Stages.Tip.Jump,
            cat = 2, wish = "今日のねずみは\nとっても\n速いにゃ！" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 0, 2, 3, 3, 4, 4 }, throws = 20, star3 = 12, star2 = 14, tip = Stages.Tip.Rainbow,
            cat = 1, wish = "虹色の\n魔法で\nケーキを2本！" },
        new() { orders = new[] { (10, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 35, star3 = 14, star2 = 20,
            boxes = new[] { (9, 1, 0f, 6.4f), (8, 1, 0f, 4.4f) }, tip = Stages.Tip.Box, party = true,
            cat = 2, wish = "まるごと1個！\nみんなで分けて\n食べるにゃ" },

        // ---- 3 週め ----
        new() { orders = new[] { (8, 1) }, bag = new[] { 3, 4, 4, 5, 5, 6 }, throws = 23, star3 = 10, star2 = 12,
            cat = 0, wish = "いちごの\nショートケーキは\n特別にゃ！" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 34, star3 = 15, star2 = 25,
            boxes = new[] { (7, 1, 0f, 5.6f), (6, 1, 1.35f, 4.2f) }, tip = Stages.Tip.Box,
            cat = 2, wish = "箱の中から\nいいにおいが\nするにゃ〜" },
        new() { orders = new[] { (4, 1), (5, 1) }, bag = new[] { 1, 2, 2, 3 }, throws = 24, star3 = 16, star2 = 18,
            puddings = new[] { (1, -1.5f, 4.0f), (1, -0.5f, 5.0f), (1, 0.5f, 4.0f), (1, 1.5f, 5.0f) }, tip = Stages.Tip.Pudding,
            cat = 0, wish = "小さなプリンが\nいっぱい\n並んでるにゃ" },
        new() { orders = new[] { (5, 3) }, bag = new[] { 2, 3, 3, 4, 4 }, throws = 16, star3 = 10, star2 = 12,
            cat = 2, wish = "チョコの\nカップケーキを\n3個！ 3個にゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 26, star3 = 14, star2 = 17,
            mice = new[] { (1.8f, 4.0f), (1.2f, 5.6f) }, tip = Stages.Tip.Mouse,
            cat = 0, wish = "ねずみさん\nちょっと\n通してにゃ！" },
        new() { orders = new[] { (7, 2) }, bag = new[] { 0, 3, 4, 4, 5, 5 }, throws = 20, star3 = 13, star2 = 15, tip = Stages.Tip.Rainbow,
            cat = 2, wish = "虹を見たにゃ！\nいいこと\nありそうにゃ" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 5, 5, 6, 6 }, throws = 27, star3 = 8, star2 = 12,
            boxes = new[] { (10, 1, 0f, 7.0f), (9, 2, -1.2f, 5.4f), (8, 1, 1.2f, 5.4f) }, tip = Stages.Tip.Ribbon, party = true,
            cat = 0, wish = "いちばん大きな\nケーキで\n乾杯にゃ！" },

        // ---- 4 週め ----
        new() { orders = new[] { (4, 3) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 16, star3 = 9, star2 = 11,
            cat = 1, wish = "いちごクリームの\nカップケーキで\nお茶会にゃ" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 4, 4, 5, 5, 6 }, throws = 24, star3 = 9, star2 = 12,
            boxes = new[] { (8, 2, 0f, 6.0f), (7, 1, 0f, 4.2f) }, tip = Stages.Tip.Ribbon,
            cat = 0, wish = "箱を開けるときが\nいちばん\nどきどきするにゃ" },
        new() { orders = new[] { (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 28, star3 = 15, star2 = 19,
            puddings = new[] { (3, -1.3f, 4.6f), (3, 0f, 4.6f), (3, 1.3f, 4.6f) }, tip = Stages.Tip.Jump,
            cat = 2, wish = "プリンの壁にゃ！\nどうやって\n越えるにゃ？" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 4, 5, 5, 6, 6, 7 }, throws = 17, star3 = 10, star2 = 12,
            cat = 1, wish = "チョコの\n2段ケーキに\nあこがれるにゃ〜" },
        new() { orders = new[] { (5, 2) }, bag = new[] { 2, 2, 3, 3 }, throws = 27, star3 = 13, star2 = 16,
            mice = new[] { (1.2f, 3.2f), (1.6f, 4.4f), (2.0f, 5.6f) }, tip = Stages.Tip.Mouse,
            cat = 1, wish = "ねずみが3匹！\n運動会にゃ！" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 0, 4, 5, 5, 6, 6 }, throws = 20, star3 = 13, star2 = 15, tip = Stages.Tip.Rainbow,
            cat = 0, wish = "虹色の日は\n夢もケーキも\n大きくにゃ！" },
        new() { orders = new[] { (10, 1) }, bag = new[] { 0, 4, 5, 5, 6, 6 }, throws = 22, star3 = 10, star2 = 12,
            boxes = new[] { (9, 1, 0f, 6.2f), (8, 1, 0f, 4.4f) }, puddings = new[] { (2, -1.4f, 5.2f), (2, 1.4f, 5.2f) }, tip = Stages.Tip.Rainbow, party = true,
            cat = 2, wish = "友だちを\nみんな呼んで\nパーティーにゃ！" },
    };
}
