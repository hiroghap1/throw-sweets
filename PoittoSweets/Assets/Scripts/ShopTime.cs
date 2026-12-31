using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// お店の時間（昼・夕方・夜）。背景とテーブルクロスが変わる。どのお店かは Shops.Current。
/// ステージは 10 面ごと、エンドレスは投げた数で進む。タイトルとステージ選択、日替わりの「今日のおやつ」では、本当の時刻に合わせる。
/// </summary>
public class ShopTime : MonoBehaviour
{
    [Serializable]
    public class Look
    {
        public Texture2D backdrop, cake, clothEnd, clothTile;
    }

    public static ShopTime Instance { get; private set; }

    [Tooltip("はじめからあるお店の、昼・夕方・夜。ほかのお店は、選んだときに読みこむ")]
    public Look[] looks;
    public Renderer backdrop, cake, clothEnd, clothTile;

    /// <summary>エンドレスで、何投ごとに時間が進むか</summary>
    public const int ThrowsPerTime = 60;
    /// <summary>パートナーモードで、何こ届けるごとに時間が進むか</summary>
    public const int ServedPerTime = 5;
    private const float FadeSeconds = 5f;

    /// <summary>いまの時間（0 = 昼、1 = 夕方、2 = 夜）</summary>
    public int Now { get; private set; }

    /// <summary>時刻のかわりに使う時間（自動テスト用。-1 = 使わない）</summary>
    public static int Forced = -1;

    private static readonly int Main = Shader.PropertyToID("_MainTex"), Next = Shader.PropertyToID("_NextTex"), Blend = Shader.PropertyToID("_Blend");
    private static readonly string[] Suffix = { "", "_Evening", "_Night" };
    private readonly System.Collections.Generic.Dictionary<(int, int), Look> loaded = new();
    private MaterialPropertyBlock block;
    private Coroutine fading;
    private int shop;

    private void Awake() => Instance = this;

    private void Start()
    {
        Now = Wanted();
        shop = Shops.Current;
        Show(LookOf(shop, Now), LookOf(shop, Now), 0f);
    }

    private Look LookOf(int shop, int time)
    {
        if (shop == 0) return looks[time];
        if (loaded.TryGetValue((shop, time), out Look look)) return look;
        string id = Shops.All[shop].id, cloth = $"Cloth{id}{(time == 2 ? "Night" : "")}"; // クロスは昼と夕方が同じ
        look = new Look
        {
            backdrop = Shops.Load<Texture2D>(id + Suffix[time]), cake = looks[time].cake,
            clothEnd = Shops.Load<Texture2D>(cloth + "_End"), clothTile = Shops.Load<Texture2D>(cloth + "_Tile"),
        };
        if (look.backdrop == null || look.clothEnd == null || look.clothTile == null) Debug.LogError($"[ShopTime] お店の絵がありません: {id}{Suffix[time]}");
        return loaded[(shop, time)] = look;
    }

    /// <summary>選んだお店へ移る</summary>
    public void Change()
    {
        if (shop == Shops.Current) return;
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(Fade(Shops.Current, Wanted(), 0.7f));
    }

    private void Update()
    {
        if (StageFlow.Freeplay && fading == null && Wanted() != Now) fading = StartCoroutine(Fade(shop, Wanted(), FadeSeconds));
    }

    private int Wanted()
    {
        if (StageFlow.Stage != null && StageFlow.Current != StageFlow.Daily) return Stages.Page(StageFlow.Current) % looks.Length;
        if (StageFlow.Current == StageFlow.Partner) return PartnerMode.Instance.Served / ServedPerTime % looks.Length;
        if (StageFlow.Current == StageFlow.Endless) return StageFlow.Instance.Used / ThrowsPerTime % looks.Length;
        if (TimeAttack.On) return Mathf.Min((int)TimeAttack.Instance.Elapsed / 60, looks.Length - 1); // 1 分ごとに、昼 → 夕方 → 夜
        return Forced >= 0 ? Forced : Application.isBatchMode ? 0 : ByClock(DateTime.Now.Hour);
    }

    /// <summary>5〜15 時は昼、16〜18 時は夕方、それ以外は夜</summary>
    public static int ByClock(int hour) => hour is >= 5 and < 16 ? 0 : hour is >= 16 and < 19 ? 1 : 2;

    private IEnumerator Fade(int nextShop, int next, float seconds)
    {
        Look from = LookOf(shop, Now), to = LookOf(nextShop, next);
        shop = nextShop;
        Now = next;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Show(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        Show(to, to, 0f);
        fading = null;
    }

    private void Show(Look from, Look to, float blend)
    {
        Set(backdrop, from.backdrop, to.backdrop, blend);
        Set(cake, from.cake, to.cake, blend);
        Set(clothEnd, from.clothEnd, to.clothEnd, blend);
        Set(clothTile, from.clothTile, to.clothTile, blend);
    }

    private void Set(Renderer target, Texture from, Texture to, float blend)
    {
        block ??= new MaterialPropertyBlock();
        block.SetTexture(Main, from);
        block.SetTexture(Next, to);
        block.SetFloat(Blend, blend);
        target.SetPropertyBlock(block);
    }
}
