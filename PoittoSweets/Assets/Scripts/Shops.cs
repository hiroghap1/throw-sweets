using System.Linq;
using UnityEngine;

/// <summary>
/// お店（パティスリー）。ステージの星を集めると新しいお店が開き、背景・テーブルクロス・日よけが変わる。遊びの中身は同じ。
/// 絵は Resources/Shops から、選んだお店の分だけを読みこむ（ArtSource/scripts/render_shops.py → generate_shop_backdrops.py、generate_cloth.py）。
/// </summary>
public static class Shops
{
    public enum Air { Sparkle, Bubble, Petal, Star, Leaf, Snow }

    public class Shop
    {
        /// <summary>絵の名前。空 = はじめからあるお店</summary>
        public string id = "";
        public string name, note;
        /// <summary>開くのに要る、ステージの星の数</summary>
        public int stars;
        /// <summary>店内をただようもの</summary>
        public Air air;
    }

    public static readonly Shop[] All =
    {
        new() { name = "いちご パティスリー", note = "いつもの おみせだにゃ！" },
        new() { id = "Sea", name = "うみべの カフェ", stars = 15, air = Air.Bubble, note = "なみの おとが するにゃ！" },
        new() { id = "Sakura", name = "さくらの ちゃや", stars = 35, air = Air.Petal, note = "おだんごも あるにゃ！" },
        new() { id = "Castle", name = "ほしぞらの おしろ", stars = 60, air = Air.Star, note = "おひめさまの きぶんだにゃ！" },
        new() { id = "Forest", name = "もりの はちみつカフェ", stars = 85, air = Air.Leaf, note = "はちみつの いいにおい！" },
        new() { id = "Snow", name = "ゆきの おかしやさん", stars = 110, air = Air.Snow, note = "ココアで あったまるにゃ！" },
    };

    public const string Title = "おみせ", Pick = "どの おみせに いくにゃ？", Opened = "\nひらいたにゃ！", Here = "いま ここ", Go = "いく", Left = "あと", More = "あと ほし{0}こで ひらくにゃ！";
    public static string AllWords => Title + Pick + Opened + Here + Go + Left + More + string.Concat(All.Select(s => s.name + s.note));

    public static bool IsOpen(int index) => Progress.TotalStars >= All[index].stars;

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

    /// <summary>開いているお店のうち、いちばん新しいもの</summary>
    public static int Newest
    {
        get
        {
            int i = All.Length - 1;
            while (!IsOpen(i)) i--;
            return i;
        }
    }

    /// <summary>お知らせがすんだお店</summary>
    public static int Seen
    {
        get => Progress.Load("shop_seen");
        set => Progress.Save("shop_seen", value);
    }

    /// <summary>まだ知らせていないお店がある。自動テストでは、調べるときだけ</summary>
    public static bool News => Newest > Seen && (Announce || !Application.isBatchMode);
    public static bool Announce;

    /// <summary>次のお店まで、あといくつ（全部開いていれば 0）</summary>
    public static int ToNext => Newest + 1 < All.Length ? All[Newest + 1].stars - Progress.TotalStars : 0;

    public static T Load<T>(string name) where T : Object => Resources.Load<T>("Shops/" + name);
}
