using System;
using System.Linq;

/// <summary>
/// 日替わりの「きょうの おやつ」。曜日ごとにテーマがあり、4 週間で一巡する（28 日は同じ内容にならない）。
/// その日にはじめてクリアすると、プレゼントが 1 つ開く。だれの端末でも、同じ日なら同じ内容。
/// 記念日は、題と猫のことばだけを取り替える。投げる数と星の基準は BalanceSim の -simDaily で測って決める。
/// ここの文字は、シーンの組み立てのときに日本語フォントへ自動で入る。
/// </summary>
public static class DailyMenu
{
    public const string Title = "きょうの おやつ", GiftNote = "クリアすると プレゼント！", DoneNote = "プレゼントは もらったにゃ！",
        Again = "タイトルへ", Tomorrow = "あしたは ", Bye = "あしたも まってるにゃ！";

    /// <summary>月曜から日曜</summary>
    public static readonly string[] Themes = { "いちごの日", "プレゼントの日", "プリンの日", "チョコの日", "かけっこの日", "にじいろの日", "パーティーの日" };

    private static readonly (int month, int day, string name, string wish)[] Holidays =
    {
        (1, 1, "おしょうがつ", "あけまして\nおめでとうにゃ！\nことしも よろしく"),
        (2, 14, "バレンタイン", "だいすきな きみと\nあまい おやつを\n食べたいにゃ！"),
        (2, 22, "ねこの日", "にゃん！ にゃん！\nにゃーん！\nねこの日にゃ！"),
        (3, 3, "ひなまつり", "ひなまつりにゃ！\nかわいい おやつで\nおいわいにゃ"),
        (3, 14, "ホワイトデー", "おかえしの\nおやつを\nつくってにゃ！"),
        (5, 5, "こどもの日", "ぼくたちも\nおやつも\n大きく なるにゃ！"),
        (7, 7, "たなばた", "ねがいごとは\nおやつを\nおなか いっぱい！"),
        (10, 31, "ハロウィン", "おやつを\nくれなきゃ\nいたずらにゃ！"),
        (12, 24, "クリスマスイブ", "こんやは\nサンタさんが\nくるにゃ〜！"),
        (12, 25, "クリスマス", "メリー\nクリスマス\nにゃ！"),
        (12, 31, "おおみそか", "ことしも いっぱい\nあそんでくれて\nありがとうにゃ！"),
    };

    private static readonly DateTime First = new(2024, 1, 1); // 月曜日

    /// <summary>日付のかわりに使う日（自動テスト用。-1 = 使わない）</summary>
    public static int Forced = -1;
    /// <summary>きょうが、2024 年 1 月 1 日から何日めか</summary>
    public static int Today => Forced >= 0 ? Forced : (DateTime.Now.Date - First).Days;
    /// <summary>いま遊んでいる日。遊んでいる途中で日付が変わっても、中身が入れ替わらないように覚えておく</summary>
    public static int Playing { get; private set; }
    public static void Begin() => Playing = Today;

    public static Stages.Stage Stage(int day) => All[day % All.Length];
    public static string Name(int day) => Holiday(day).name ?? Themes[day % 7];
    public static string Wish(int day) => Holiday(day).wish ?? Stage(day).wish;

    private static (int month, int day, string name, string wish) Holiday(int day)
    {
        DateTime date = First.AddDays(day);
        return Holidays.FirstOrDefault(h => h.month == date.Month && h.day == date.Day);
    }

    /// <summary>その日のプレゼントを、もうもらったか</summary>
    public static bool Cleared(int day) => Progress.Load("daily_done", -1) == day;
    public static void SetCleared(int day) => Progress.Save("daily_done", day);

    public static string AllWords => Title + GiftNote + DoneNote + Again + Tomorrow + Bye + string.Concat(Themes) + string.Concat(Holidays.Select(h => h.name + h.wish)) + string.Concat(All.Select(s => s.wish + Stages.TipText(s.tip)));

    /// <summary>1 週めの月曜から順に 28 日ぶん。bag の 0 は、にじいろマカロン</summary>
    public static readonly Stages.Stage[] All =
    {
        // ---- 1 週め ----
        new() { orders = new[] { (4, 1), (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 30, star3 = 20, star2 = 24,
            cat = 0, wish = "いちごの おやつを\nふたつ\n食べたいにゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 45, star3 = 22, star2 = 32,
            boxes = new[] { (6, 1, 0f, 5.8f), (5, 1, -1.3f, 4.4f), (5, 1, 1.3f, 4.4f) }, tip = Stages.Tip.Box,
            cat = 1, wish = "プレゼントが\n3つも\nとどいたにゃ！" },
        new() { orders = new[] { (5, 2) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 28, star3 = 19, star2 = 22,
            puddings = new[] { (3, -0.9f, 4.2f), (3, 0.9f, 5.4f) }, tip = Stages.Tip.Pudding,
            cat = 2, wish = "ぷるんぷるんの\nプリンが\n2こにゃ！" },
        new() { orders = new[] { (3, 2), (5, 1) }, bag = new[] { 1, 1, 2, 2, 2 }, throws = 38, star3 = 25, star2 = 29,
            cat = 2, wish = "チョコなら\nいくらでも\n入るにゃ〜" },
        new() { orders = new[] { (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 34, star3 = 21, star2 = 25,
            mice = new[] { (1.4f, 3.6f), (1.4f, 5.2f) }, tip = Stages.Tip.Mouse,
            cat = 1, wish = "ねずみと\nかけっこ！\nよーい どん！" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 0, 3, 4, 4, 5, 5 }, throws = 26, star3 = 16, star2 = 19, tip = Stages.Tip.Rainbow,
            cat = 0, wish = "にじいろマカロンが\nいっぱい\n出てくる 日にゃ！" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 4, 5, 5, 6, 6 }, throws = 27, star3 = 15, star2 = 19,
            boxes = new[] { (10, 1, 0f, 6.8f), (9, 2, 1.1f, 5.0f), (8, 1, -1.1f, 5.0f) }, tip = Stages.Tip.Ribbon, party = true,
            cat = 1, wish = "にちようびは\nみんなで\nパーティーにゃ！" },

        // ---- 2 週め ----
        new() { orders = new[] { (6, 2) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 18, star3 = 12, star2 = 14,
            cat = 1, wish = "ふわふわの\nいちごロールを\n2本 くださいにゃ" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 32, star3 = 21, star2 = 25,
            boxes = new[] { (5, 1, -1.15f, 4.6f), (5, 1, 1.15f, 4.6f), (5, 2, 0f, 6.0f) }, tip = Stages.Tip.Ribbon,
            cat = 0, wish = "リボンの箱は\nだれからの\nプレゼントかにゃ？" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 25, star3 = 17, star2 = 19,
            puddings = new[] { (2, -1.4f, 4.2f), (2, 0f, 5.2f), (2, 1.4f, 4.2f) }, tip = Stages.Tip.Jump,
            cat = 1, wish = "プリンの おやまを\nとびこえて\nほしいにゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 27, star3 = 17, star2 = 20,
            cat = 0, wish = "ぐるぐる チョコの\nロールケーキ！\nめが まわるにゃ" },
        new() { orders = new[] { (4, 2) }, bag = new[] { 1, 2, 2, 3 }, throws = 16, star3 = 11, star2 = 13,
            mice = new[] { (2.2f, 4.4f) }, tip = Stages.Tip.Jump,
            cat = 2, wish = "きょうの ねずみは\nとっても\nはやいにゃ！" },
        new() { orders = new[] { (6, 2) }, bag = new[] { 0, 2, 3, 3, 4, 4 }, throws = 22, star3 = 15, star2 = 17, tip = Stages.Tip.Rainbow,
            cat = 1, wish = "にじいろの\nまほうで\nケーキを 2本！" },
        new() { orders = new[] { (10, 1) }, bag = new[] { 4, 4, 5, 5, 6, 6 }, throws = 44, star3 = 19, star2 = 28,
            boxes = new[] { (9, 1, 0f, 6.4f), (8, 1, 0f, 4.4f) }, tip = Stages.Tip.Box, party = true,
            cat = 2, wish = "まるごと 1こ！\nみんなで わけて\n食べるにゃ" },

        // ---- 3 週め ----
        new() { orders = new[] { (8, 1) }, bag = new[] { 3, 4, 4, 5, 5, 6 }, throws = 24, star3 = 15, star2 = 18,
            cat = 0, wish = "いちごの\nショートケーキは\nとくべつにゃ！" },
        new() { orders = new[] { (8, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 46, star3 = 20, star2 = 26,
            boxes = new[] { (7, 1, 0f, 5.6f), (6, 1, 1.35f, 4.2f) }, tip = Stages.Tip.Box,
            cat = 2, wish = "箱の中から\nいい においが\nするにゃ〜" },
        new() { orders = new[] { (4, 1), (5, 1) }, bag = new[] { 1, 2, 2, 3 }, throws = 26, star3 = 18, star2 = 20,
            puddings = new[] { (1, -1.5f, 4.0f), (1, -0.5f, 5.0f), (1, 0.5f, 4.0f), (1, 1.5f, 5.0f) }, tip = Stages.Tip.Pudding,
            cat = 0, wish = "ちいさな プリンが\nいっぱい\nならんでるにゃ" },
        new() { orders = new[] { (5, 3) }, bag = new[] { 2, 3, 3, 4, 4 }, throws = 16, star3 = 11, star2 = 13,
            cat = 2, wish = "チョコの\nカップケーキを\n3こ！ 3こにゃ！" },
        new() { orders = new[] { (7, 1) }, bag = new[] { 2, 3, 3, 4, 4, 5 }, throws = 29, star3 = 18, star2 = 21,
            mice = new[] { (1.8f, 4.0f), (1.2f, 5.6f) }, tip = Stages.Tip.Mouse,
            cat = 0, wish = "ねずみさん\nちょっと\nとおしてにゃ！" },
        new() { orders = new[] { (7, 2) }, bag = new[] { 0, 3, 4, 4, 5, 5 }, throws = 22, star3 = 15, star2 = 18, tip = Stages.Tip.Rainbow,
            cat = 2, wish = "にじを みたにゃ！\nいいこと\nありそうにゃ" },
        new() { orders = new[] { (11, 1) }, bag = new[] { 5, 5, 6, 6 }, throws = 36, star3 = 13, star2 = 17,
            boxes = new[] { (10, 2, 0f, 6.8f), (9, 1, -1.1f, 5.0f), (8, 1, 1.1f, 5.0f) }, tip = Stages.Tip.Ribbon, party = true,
            cat = 0, wish = "いちばん 大きな\nケーキで\nかんぱいにゃ！" },

        // ---- 4 週め ----
        new() { orders = new[] { (4, 3) }, bag = new[] { 1, 2, 2, 3, 3 }, throws = 17, star3 = 12, star2 = 14,
            cat = 1, wish = "いちごクリームの\nカップケーキで\nおちゃかいにゃ" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 4, 4, 5, 5, 6 }, throws = 24, star3 = 15, star2 = 18,
            boxes = new[] { (8, 2, 0f, 6.0f), (7, 1, 0f, 4.2f) }, tip = Stages.Tip.Ribbon,
            cat = 0, wish = "箱を あけるときが\nいちばん\nどきどきするにゃ" },
        new() { orders = new[] { (6, 1) }, bag = new[] { 1, 2, 2, 3, 3, 4 }, throws = 28, star3 = 19, star2 = 22,
            puddings = new[] { (3, -1.3f, 4.6f), (3, 0f, 4.6f), (3, 1.3f, 4.6f) }, tip = Stages.Tip.Jump,
            cat = 2, wish = "プリンの かべにゃ！\nどうやって\nこえるにゃ？" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 4, 5, 5, 6, 6, 7 }, throws = 20, star3 = 13, star2 = 16,
            cat = 1, wish = "チョコの\n2だんケーキに\nあこがれるにゃ〜" },
        new() { orders = new[] { (5, 2) }, bag = new[] { 2, 2, 3, 3 }, throws = 27, star3 = 18, star2 = 21,
            mice = new[] { (1.2f, 3.2f), (1.6f, 4.4f), (2.0f, 5.6f) }, tip = Stages.Tip.Mouse,
            cat = 1, wish = "ねずみが 3びき！\nうんどうかいにゃ！" },
        new() { orders = new[] { (9, 1) }, bag = new[] { 0, 4, 5, 5, 6, 6 }, throws = 27, star3 = 13, star2 = 17, tip = Stages.Tip.Rainbow,
            cat = 0, wish = "にじいろの日は\nゆめも ケーキも\n大きくにゃ！" },
        new() { orders = new[] { (10, 1) }, bag = new[] { 0, 4, 5, 5, 6, 6 }, throws = 23, star3 = 10, star2 = 13,
            boxes = new[] { (9, 1, 0f, 6.2f), (8, 1, 0f, 4.4f) }, puddings = new[] { (2, -1.4f, 5.2f), (2, 1.4f, 5.2f) }, tip = Stages.Tip.Rainbow, party = true,
            cat = 2, wish = "おともだちを\nぜんぶ よんで\nパーティーにゃ！" },
    };
}
