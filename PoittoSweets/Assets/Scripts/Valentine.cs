using UnityEngine;

/// <summary>
/// バレンタインの期間（2027 年 2 月 1 日〜 22 日）と、「チョコの箱」のたまり方。箱の画面は ChocoBox。
/// チョコのお菓子を作るとハートのチョコがたまり、PerCell 個ごとに箱が 1 マス埋まる。横 1 段（3 マス）そろうたびに、ごほうびが 1 つ。
/// どの遊びでもたまり、休んだ日があっても損をしない。もらったお話とお店は、期間が終わっても残る。日付は端末の時計（DailyMenu.Today）で決める。
/// </summary>
public static class Valentine
{
    public static readonly int First = DailyMenu.DayOf(2027, 2, 1), Final = DailyMenu.DayOf(2027, 2, 22);
    /// <summary>はじまる何日前から、タイトルでお知らせするか</summary>
    public const int NoticeDays = 21;

    public static bool On => DailyMenu.Today >= First && DailyMenu.Today <= Final;
    public static bool Soon => DailyMenu.Today >= First - NoticeDays && DailyMenu.Today < First;

    public const int PerRow = 3, Rows = 4, Cells = PerRow * Rows;
    /// <summary>1 マス埋めるのに要る、ハートのチョコの数。BalanceSim で測って、1 日 10 分ほどで 1 週間くらいになるように決めた</summary>
    public const int PerCell = 20;

    /// <summary>このお菓子を作るとたまる、ハートのチョコの数</summary>
    public static int Worth(int tier) => tier switch { 3 => 1, 5 => 2, 7 => 4, 9 => 8, _ => 0 };
    /// <summary>チョコのお菓子（チョコシュー、チョコカップケーキ、チョコロール、チョコの 2 段ケーキ）</summary>
    public static readonly int[] Tiers = { 3, 5, 7, 9 };

    /// <summary>箱の 1 段ごとの、ごほうび</summary>
    public enum Reward { Rainbow, Story, Paw, Shop }

    public static int Points
    {
        get => Progress.Load("choco_points");
        set => Progress.Save("choco_points", value);
    }
    /// <summary>埋まるマスの数</summary>
    public static int Filled => Mathf.Min(Points / PerCell, Cells);
    /// <summary>そのうち、箱の画面で入れるところを見せた数。ごほうびは、このときに渡す</summary>
    public static int Shown
    {
        get => Progress.Load("choco_shown");
        set => Progress.Save("choco_shown", value);
    }
    public static bool Full => Filled >= Cells;
    /// <summary>まだ箱に入れて見せていないチョコがある（期間が終わったあとでも、開ける）</summary>
    public static bool News => Shown < Filled;
    public static bool Has(Reward reward) => Shown >= ((int)reward + 1) * PerRow;

    /// <summary>箱を見せた: 0 = まだ、1 = はじまる前のお知らせ、2 = はじまってから</summary>
    public static int Seen
    {
        get => Progress.Load("choco_seen");
        set => Progress.Save("choco_seen", value);
    }
    /// <summary>はじまってから、まだ一度も箱を見ていない</summary>
    public static bool Fresh => On && Seen < 2;
    /// <summary>タイトルに箱のボタンを出す</summary>
    public static bool Visible => On || Soon || News;

    // ---- 画面のことば ----
    public const string Title = "チョコの箱", Until = "2月22日まで！\n", Next = "あと{0}個で次の1粒にゃ！",
        About = "チョコのお菓子を作ると\nハートのチョコがたまるにゃ！", Teaser = "2月1日から\nチョコの箱がはじまるにゃ！",
        Got = "をもらったにゃ！", GotStory = "ないしょのお話が\n読めるようになったにゃ！", GotShop = "箱がいっぱいにゃ！\n「ショコラ工房」が開くにゃ！",
        Done = "箱がいっぱいにゃ！\nありがとにゃ〜！", Over = "また来年にゃ！", Works = "このお菓子でたまるにゃ",
        ShopNeed = "チョコの箱", ShopMore = "チョコの箱がいっぱいになると\n開くにゃ！";
    public static string AllWords => Title + Until + Next + About + Teaser + Got + GotStory + GotShop + Done + Over + Works + ShopNeed + ShopMore + "粒0123456789/";
}
