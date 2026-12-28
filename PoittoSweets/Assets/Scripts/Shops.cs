using System.Linq;
using UnityEngine;

/// <summary>
/// お店（パティスリー）。ステージの星を集めると新しいお店が開き、背景・テーブルクロス・日よけが変わる。遊びの中身は同じ。
/// 絵は Resources/Shops から、選んだお店の分だけを読みこむ（ArtSource/scripts/render_shops.py → generate_shop_backdrops.py、generate_cloth.py）。
/// </summary>
public static class Shops
{
    public enum Air { Sparkle, Bubble, Petal, Star, Leaf, Snow, Heart }

    public class Shop
    {
        /// <summary>絵の名前。空 = はじめからあるお店</summary>
        public string id = "";
        public string name, note;
        /// <summary>開くのに要る、ステージの星の数</summary>
        public int stars;
        /// <summary>星ではなく、バレンタインの「チョコの箱」をいっぱいにすると開く。期間のほかは、持っている人にだけ見せる</summary>
        public bool box;
        /// <summary>店内をただようもの</summary>
        public Air air;
    }

    public static readonly Shop[] All =
    {
        new() { name = "いちごパティスリー", note = "いつものお店だにゃ！" },
        new() { id = "Sea", name = "海辺のカフェ", stars = 15, air = Air.Bubble, note = "波の音がするにゃ！" },
        new() { id = "Sakura", name = "桜の茶屋", stars = 35, air = Air.Petal, note = "お団子もあるにゃ！" },
        new() { id = "Castle", name = "星空のお城", stars = 60, air = Air.Star, note = "お姫さまの気分だにゃ！" },
        new() { id = "Forest", name = "森のはちみつカフェ", stars = 85, air = Air.Leaf, note = "はちみつのいい香り！" },
        new() { id = "Snow", name = "雪のお菓子屋さん", stars = 110, air = Air.Snow, note = "ココアで温まるにゃ！" },
        new() { id = "Choco", name = "ショコラ工房", box = true, air = Air.Heart, note = "チョコの香りだにゃ〜！" },
    };

    public const string Title = "お店", Pick = "どのお店に行くにゃ？", Opened = "が\n開いたにゃ！", Here = "今ここ", Go = "行く", Left = "あと", More = "星があと{0}個で開くにゃ！";
    public static string AllWords => Title + Pick + Opened + Here + Go + Left + More + string.Concat(All.Select(s => s.name + s.note));

    public static bool IsOpen(int index) => All[index].box ? Valentine.Has(Valentine.Reward.Shop) : Progress.TotalStars >= All[index].stars;
    /// <summary>お店選びに出すか</summary>
    public static bool IsVisible(int index) => !All[index].box || IsOpen(index) || Valentine.On;

    /// <summary>いまいるお店</summary>
    public static int Current
    {
        get
        {
            int i = Progress.Load("shop");
            return i >= 0 && i < All.Length && IsOpen(i) ? i : 0;
        }
        set => Progress.Save("shop", value);
    }

    /// <summary>星で開くお店のうち、いま開いているいちばん新しいもの</summary>
    public static int Newest
    {
        get
        {
            int i = All.Length - 1;
            while (All[i].box || !IsOpen(i)) i--;
            return i;
        }
    }

    /// <summary>お知らせがすんだ、星で開くお店</summary>
    public static int Seen
    {
        get => Progress.Load("shop_seen");
        set => Progress.Save("shop_seen", value);
    }

    /// <summary>開いているのに、まだ知らせていないお店か</summary>
    public static bool IsNew(int index) => IsOpen(index) && (All[index].box ? Progress.Load("shop_seen_" + All[index].id + Valentine.Record) == 0 : index > Seen);
    public static void SetSeen()
    {
        Seen = Newest;
        foreach (Shop s in All)
            if (s.box && Valentine.Has(Valentine.Reward.Shop)) Progress.Save("shop_seen_" + s.id + Valentine.Record, 1);
    }
    public static bool AnyNew => Enumerable.Range(0, All.Length).Any(IsNew);

    /// <summary>まだ知らせていないお店がある。自動テストでは、調べるときだけ</summary>
    public static bool News => AnyNew && (Announce || !Application.isBatchMode);
    public static bool Announce;

    /// <summary>次のお店まで、あといくつ（全部開いていれば 0）</summary>
    public static int ToNext => All.Skip(Newest + 1).FirstOrDefault(s => !s.box) is { } next ? next.stars - Progress.TotalStars : 0;

    public static T Load<T>(string name) where T : Object => Resources.Load<T>("Shops/" + name);
}
