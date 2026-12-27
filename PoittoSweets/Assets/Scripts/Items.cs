using System.Linq;

/// <summary>
/// 星を集めるともらえるアイテム。クリアでもらった星が StarsPerGift 個たまるごとに、プレゼントが 1 つ開く。
/// 中身は運にせず、Order の順にまわす。name / text の文字は、シーンの組み立てのときに日本語フォントへ自動で入る。
/// </summary>
public static class Items
{
    public enum Kind { Rainbow, Paw, Swap }

    public const int StarsPerGift = 5;

    /// <summary>1 回のプレゼントでもらえる数</summary>
    public static int Amount(Kind kind) => kind == Kind.Swap ? 2 : 1;

    public static readonly (string name, string text)[] Info =
    {
        ("にじいろマカロン", "どの お菓子とも くっついて\n大きくなる まほうのマカロン！"),
        ("ねこパンチ", "手前の お菓子を 3つ\nぽいっと かたづけるにゃ！"),
        ("いれかえ 2回ぶん", "NEXTを タップして\nいつでも つかえるにゃ！"),
    };

    private static readonly Kind[] Order = { Kind.Rainbow, Kind.Paw, Kind.Swap };

    // これまでに集めた星。この機能より前に取った星（ステージごとの記録）も数える
    private static int Total => Progress.Load("star_total", Enumerable.Range(1, Stages.All.Length).Sum(Progress.Stars));
    private static int Given => Progress.Load("gifts");

    /// <summary>次のプレゼントに向けてたまっている星。StarsPerGift 以上なら、まだ開けていないプレゼントがある</summary>
    public static int Gauge => Total - Given * StarsPerGift;

    /// <summary>ステージごとの記録を更新する前に呼ぶ（合計を先に確定させ、同じ星を 2 回数えないため）</summary>
    public static void AddStars(int stars) => Progress.Save("star_total", Total + stars);

    public static int Count(Kind kind) => Progress.Load($"item_{kind}");

    public static Kind OpenGift()
    {
        Kind kind = Order[Given % Order.Length];
        Progress.Save("gifts", Given + 1);
        Give(kind);
        return kind;
    }

    public static void Give(Kind kind) => Progress.Save($"item_{kind}", Count(kind) + Amount(kind));

    public static bool Use(Kind kind)
    {
        int n = Count(kind);
        if (n <= 0) return false;
        Progress.Save($"item_{kind}", n - 1);
        return true;
    }
}
