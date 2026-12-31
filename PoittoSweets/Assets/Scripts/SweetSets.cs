using System.Linq;
using UnityEngine;

/// <summary>
/// お菓子のセット。11 種類の見た目と名前だけが変わり、大きさ・重さ・点数は基本セットと同じ（だから記録も共通）。
/// 使うのはエンドレスとタイムアタックだけ。ステージ・日替わり・おねだりは、猫のことばがお菓子の名前を言うので、いつも基本セット。
/// 基本セットのほかは Resources/Sets から、使うときにだけ読みこむ（絵は ArtSource/scripts/render_wagashi.py → generate_wagashi_sprites.py）。
/// </summary>
public static class SweetSets
{
    public class Set
    {
        /// <summary>置き場所と記録の名前。空 = 基本セット</summary>
        public string id = "";
        public string name, tab, note;
        /// <summary>このお店（Shops.All の番号）が開くと使える</summary>
        public int shop;
        /// <summary>お菓子の名前。0 番 = 図鑑のおまけ（11 種類を全部見つけると会える）、1〜11 = 育つ順</summary>
        public string[] sweets;
    }

    public static readonly Set[] All =
    {
        new() { name = "基本セット", tab = "基本", note = "いつものお菓子だにゃ！" },
        new()
        {
            id = "Wagashi", name = "和菓子セット", tab = "和菓子", note = "ほっこり和菓子だにゃ〜！", shop = 2,
            sweets = new[] { "お抹茶", "金平糖", "桜もち", "うぐいす餅", "いちご大福", "どら焼き", "水まんじゅう", "たい焼き", "三色団子", "練り切り", "あんみつ", "紅白まんじゅう" },
        },
    };

    public const string Pick = "どのお菓子で遊ぶにゃ？", Locked = "「{0}」が開くと遊べるにゃ！", Meet = "「{0}」が開くと会えるにゃ！", Opened = "{0}でも\n遊べるようになったにゃ！";
    public static string AllWords => Pick + Locked + Meet + Opened + string.Concat(All.Select(s => s.name + s.tab + s.note + (s.sweets == null ? "" : string.Concat(s.sweets))));

#if POITTO_VALENTINE
    public static bool IsOpen(int set) => true; // 実機でのお試し用（IosBuild の -valentine）
#else
    public static bool IsOpen(int set) => set == 0 || Shops.IsOpen(All[set].shop);
#endif

    /// <summary>選んでいるセット</summary>
    public static int Current
    {
        get
        {
            int i = Progress.Load("sweet_set");
            return i >= 0 && i < All.Length && IsOpen(i) ? i : 0;
        }
        set => Progress.Save("sweet_set", value);
    }

    /// <summary>いまの遊びで使うセット</summary>
    public static int Playing => StageFlow.Scoring ? Current : 0;

    /// <summary>開いているのに、まだ「自由に遊ぶ」で見せていないセットか</summary>
    public static bool IsNew(int set) => set > 0 && IsOpen(set) && Progress.Load($"set_seen_{All[set].id}") == 0;
    public static void SetSeen(int set) => Progress.Save($"set_seen_{All[set].id}", 1);
    public static bool AnyNew => Enumerable.Range(0, All.Length).Any(IsNew);

    public static SweetData Load(int set, int tier) => Resources.Load<SweetData>($"Sets/{All[set].id}/T{tier:00}");

    /// <summary>この遊びで使うお菓子（ティア昇順）。basic = 基本セット</summary>
    public static SweetData[] Dress(SweetData[] basic)
    {
        int set = Playing;
        return set == 0 ? basic : basic.Select(d => Load(set, d.tier)).ToArray();
    }
}
