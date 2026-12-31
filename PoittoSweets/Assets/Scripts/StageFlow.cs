using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// タイトル → ステージ選択 → 注文をこなす → 結果 の流れ。選んだステージは static で持ち、シーンを読み直して始める。
/// </summary>
[DefaultExecutionOrder(-50)]
public class StageFlow : MonoBehaviour
{
    public const int Title = -2, Select = -1, Endless = 0, Partner = 1000, Daily = 2000, Timed = 3000;

    /// <summary>1〜 = ステージ番号、0 = エンドレス、-1 = 選択画面、-2 = タイトル、1000 = パートナーモード、2000 = 日替わりの「今日のおやつ」、3000 = タイムアタック</summary>
    public static int Current = Title;
    /// <summary>お菓子を投げて遊ぶ画面（タイトルと選択画面ではない）</summary>
    public static bool Playing => Current >= Endless;
    public static StageFlow Instance { get; private set; }
    public static Stages.Stage Stage => Current is > 0 and < Partner ? Stages.All[Current - 1] : Current == Daily ? DailyMenu.Stage(DailyMenu.Playing) : null;
    /// <summary>注文の決まっていない遊び（エンドレス・パートナーモード・タイムアタック）</summary>
    public static bool Freeplay => Current is Endless or Partner or Timed;
    /// <summary>得点を競う遊び（エンドレスとタイムアタック）</summary>
    public static bool Scoring => Current is Endless or Timed;

    /// <summary>ポーズと結果の画面から、ひとつ前の画面へ戻るボタンの文字</summary>
    public static string MenuLabel => Current switch { Partner => PartnerMode.Again, Daily => DailyMenu.Again, _ => Words.ToStages };

    [Serializable]
    public class Slot
    {
        public RectTransform root;
        public RawImage icon;
        public TextMeshProUGUI count;
        public GameObject check;
    }

    [Serializable]
    public class Tile
    {
        public GameObject root;
        public TextMeshProUGUI label;
        public RawImage[] icons;
        public TextMeshProUGUI[] counts;
        public Image[] stars;
    }

    [Serializable]
    public class Tab
    {
        public RectTransform root;
        public Image art;
        public TextMeshProUGUI label;
        [Tooltip("まだ開いていないときの、錠前と「あと何個」")]
        public GameObject locked, star;
        public RectTransform padlock;
        public TextMeshProUGUI need;
    }

    [Header("遊んでいる間の表示")]
    [Tooltip("選択画面では隠すもの（ポーズボタンと NEXT）")]
    public GameObject[] playOnly;
    public GameObject orderCard;
    public TextMeshProUGUI orderTitle;
    public Slot[] slots;
    public GameObject throwsCard;
    public TextMeshProUGUI throwsText;
    [Tooltip("届けるお菓子の絵を飛ばす場所（HUD 全体）")]
    public RectTransform flyLayer;

    [Tooltip("注文した猫")]
    public CatView cat;
    [Tooltip("エンドレスのパーティーで、奥のケーキから飛び出す 3 びき")]
    public CatView[] finaleCats;
    public GiftBox boxPrefab;
    public Pudding puddingPrefab;
    public ToyMouse mousePrefab;
    public Honey honeyPrefab;
    public SpinPlate platePrefab;

    [Tooltip("いまクリアすればもらえる星")]
    public Image[] liveStars;

    [Header("ステージの説明")]
    public GameObject introPanel;
    public RectTransform introCard;
    public TextMeshProUGUI introTitle;
    public Slot[] introSlots;
    [Tooltip("星 3 / 2 / 1 の条件")]
    public TextMeshProUGUI[] introRules;
    public CatView introCat;
    public TextMeshProUGUI introWish;
    public Image introName;
    [Tooltip("猫ごとの名札。リボンや首輪と色をそろえる")]
    public Sprite[] nameTags;
    public TextMeshProUGUI introNameText;
    public TextMeshProUGUI introHint;
    [Tooltip("星の条件の見出し。日替わりでは、プレゼントのお知らせになる")]
    public TextMeshProUGUI introNote;
    [Tooltip("ヒントの横に出す、仕掛けの絵。Stages.Tip の順（仕掛けでないものは空）")]
    public Texture2D[] tipPictures;
    public RawImage introTip;

    [Header("ステージ選択")]
    public GameObject selectPanel;
    [Tooltip("1 ページ分。中身は選んだページに合わせて入れ替える")]
    public Tile[] tiles;
    public Tab[] tabs;
    public Sprite tabOn, tabOff, tabLocked;
    [Tooltip("エンドレスか、タイムアタックか")]
    public ModePicker modes;

    [Header("結果")]
    public GameObject resultPanel;
    public TextMeshProUGUI resultTitle;
    public TextMeshProUGUI resultInfo;
    public Image[] resultStars;
    public GameObject nextButton;
    [Tooltip("「ステージへ」。遊びによって「ねこを えらぶ」「タイトルへ」になる")]
    public TextMeshProUGUI resultMenuLabel;
    public RectTransform resultRays;
    public RectTransform resultCard;
    [Tooltip("左・中央・右。ふだんは中央だけ、最後のステージは 3 びき")]
    public CatView[] resultCats;
    public Sprite starOn, starOff;
    [Tooltip("エンドレスの得点")]
    public TextMeshProUGUI resultScore;
    [Tooltip("クリアでないときの囲み。エンドレスは一番大きく育ったお菓子、ステージは届けられなかった注文")]
    public GameObject resultBox;
    public TextMeshProUGUI resultBoxTitle, resultBoxName;
    public Slot[] resultSlots;

    [Header("星のメーターとアイテム")]
    public ItemBar items;
    public Encore encore;
    public StarGauge selectGauge, resultGauge;
    public ShopPicker shops;

    /// <summary>あと何回投げられるか（いま持っている分を含む）</summary>
    public int ThrowsLeft { get; private set; } = int.MaxValue;
    public int Used { get; private set; }
    private bool refunded; // お皿で投げる数がもどった（実際に投げた数は Used より多い）
    /// <summary>合成した回数</summary>
    public int Merges { get; private set; }
    public bool CanSpawn => Playing && ThrowsLeft > 0 && !encore.Busy && !introPanel.activeSelf && (Current != Partner || PartnerMode.Instance.CanThrow) && !(Current == Timed && TimeAttack.Instance.Closed);

    private int[] left;  // まだ作っていない数
    private int[] shown; // カードに出ている数（届いてから減らす）
    private float lastAction;
    /// <summary>最後に投げたか、合成した時刻</summary>
    public float LastAction => lastAction;
    private int liveCount = 3;
    private static bool showIntro; // 選んだとき・次へ進んだときだけ説明を出す（やり直しでは出さない）

    private void Awake()
    {
        Instance = this;
        if (Stage == null) return;
        left = Stage.orders.Select(o => o.count).ToArray();
        shown = (int[])left.Clone();
        ThrowsLeft = Stage.throws;
    }

    private void Start()
    {
        bool stage = Stage != null, partner = Current == Partner, timed = Current == Timed; // パートナーモードの中身は PartnerMode、時計とメダルは TimeAttack が入れる
        foreach (var go in playOnly) go.SetActive(Playing);
        foreach (var c in finaleCats) c.gameObject.SetActive(false);
        GameManager.Instance.scoreText.gameObject.SetActive(Scoring);
        orderCard.SetActive(stage || partner);
        throwsCard.SetActive(stage || partner || timed);
        resultPanel.SetActive(false);
        selectPanel.SetActive(Current == Select);
        introPanel.SetActive(stage && showIntro);
        cat.gameObject.SetActive(partner || timed || (stage && !showIntro)); // 説明と結果の画面には大きな猫がいるので、同じ猫を 2 ひき見せない
        showIntro = false;
        if (Current == Select)
        {
            OpenSelect();
            StartCoroutine(items.Fill(selectGauge, 0));
        }
        if (!stage) return;

        orderTitle.text = Current == Daily ? DailyMenu.Name(DailyMenu.Playing) : Words.Stage(Current);
        cat.Set(Stage.cat, CatView.Mood.Wait);
        foreach (var (tier, locks, x, z) in Stage.boxes)
            Instantiate(boxPrefab).Setup(MergeSystem.Instance.tiers[tier - 1], locks, x, z);
        foreach (var (size, x, z) in Stage.puddings) Instantiate(puddingPrefab).Setup(size, x, z);
        for (int i = 0; i < Stage.honey.Length; i++) Instantiate(honeyPrefab).Setup(Stage.honey[i].x, Stage.honey[i].z, i);
        for (int i = 0; i < Stage.plates.Length; i++) Instantiate(platePrefab).Setup(Stage.plates[i].x, Stage.plates[i].z, i);
        for (int i = 0; i < Stage.mice.Length; i++) Instantiate(mousePrefab).Setup(Stage.mice[i].speed, Stage.mice[i].z, i);
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].root.gameObject.SetActive(i < left.Length);
            if (i >= left.Length) continue;
            slots[i].root.anchoredPosition = new Vector2((i - (left.Length - 1) * 0.5f) * 236f, 0f);
            SetIcon(slots[i].icon, MergeSystem.Instance.tiers[Stage.orders[i].tier - 1]);
            ShowSlot(i);
        }
        ShowThrows();
        SetStars(liveStars, 3);
        if (introPanel.activeSelf) ShowIntro();
    }

    private void ShowIntro()
    {
        introTitle.text = Current == Daily ? DailyMenu.Name(DailyMenu.Playing) : Words.Stage(Current);
        if (Current == Daily) introNote.text = DailyMenu.Cleared(DailyMenu.Playing) ? DailyMenu.DoneNote : DailyMenu.GiftNote;
        for (int i = 0; i < introSlots.Length; i++)
        {
            introSlots[i].root.gameObject.SetActive(i < left.Length);
            if (i >= left.Length) continue;
            introSlots[i].root.anchoredPosition += Vector2.right * ((i - (left.Length - 1) * 0.5f) * 300f);
            SetIcon(introSlots[i].icon, MergeSystem.Instance.tiers[Stage.orders[i].tier - 1]);
            introSlots[i].count.text = $"×{left[i]}";
        }
        introCat.Set(Stage.cat, CatView.Mood.Want);
        introCat.Hop();
        introWish.text = Current == Daily ? DailyMenu.Wish(DailyMenu.Playing) : Stage.wish;
        introNameText.text = Stages.CatNames[Stage.cat];
        introName.sprite = nameTags[Stage.cat];
        introHint.text = Stages.TipText(Stage.tip);
        Texture2D picture = tipPictures[(int)(Stage.tip == Stages.Tip.Jump && Stage.mice.Length == 0 ? Stages.Tip.Pudding : Stage.tip)]; // とびこえる相手の絵
        bool rainbow = Stage.tip == Stages.Tip.Rainbow;
        introTip.gameObject.SetActive(picture != null || rainbow);
        introTip.texture = picture;
        introTip.uvRect = Stage.tip is Stages.Tip.Box or Stages.Tip.Ribbon // 箱の絵は左右 2 マス（リボンなし / あり）、ほかは表情の 4 マス
            ? new Rect(Stage.tip == Stages.Tip.Ribbon ? 0.5f : 0f, 0f, 0.5f, 1f) : new Rect(0.02f, 0.58f, 0.46f, 0.42f);
        if (rainbow) SetIcon(introTip, items.rainbow);
        introHint.rectTransform.anchoredPosition = new Vector2(introTip.gameObject.activeSelf ? 52f : 0f, introHint.rectTransform.anchoredPosition.y);
        introHint.rectTransform.sizeDelta = new Vector2(introTip.gameObject.activeSelf ? 510f : 620f, introHint.rectTransform.sizeDelta.y);
        SoundPlayer.Meow();
        int[] limits = { Stage.star3, Stage.star2, Stage.throws };
        for (int i = 0; i < 3; i++) introRules[i].text = $"{limits[i]}投以内";
        StartCoroutine(PopIn(introCard));
    }

    // カードが弾みながら出てくる
    public static IEnumerator PopIn(RectTransform card)
    {
        for (float t = 0f; t < 0.32f; t += Mathf.Min(PauseMenu.IsPaused ? Time.unscaledDeltaTime : Time.deltaTime, 0.04f)) // ポーズ中も動く。読み込み直後の長い 1 コマでは飛ばさない
        {
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, UiFx.Overshoot(t / 0.32f));
            yield return null;
        }
        card.localScale = Vector3.one;
    }

    private void Update()
    {
        // 投げ終わったら、転がって合わさるのを待ってから締める
        if (Stage == null || ThrowsLeft > 0 || encore.Busy || GameManager.Instance.IsGameOver) return;
        if (Time.time - lastAction > 3.5f && !encore.Offer(false)) GameManager.Instance.End(false, Words.OutOfThrows);
    }

    public void OnThrown()
    {
        Used++;
        lastAction = Time.time;
        if (Current == Partner) PartnerMode.Instance.OnThrown();
        if (Current == Timed) TimeAttack.Instance.OnThrown();
        if (Stage == null) return;
        ThrowsLeft--;
        ShowThrows();
    }

    /// <summary>合成のたびに呼ばれる。続けて合成したり、注文まであと一歩になったりすると、猫が反応する</summary>
    public void OnMerged(SweetData made, int combo)
    {
        Merges++;
        if (Current == Endless || GameManager.Instance.IsGameOver) return;
        bool near = Stage != null ? Stage.orders.Any(o => o.tier == made.tier + 1) : Current == Partner && PartnerMode.Instance.Want == made.tier + 1;
        if (combo >= 2) cat.Show(CatView.Mood.Happy, 1.0f);
        else if (near) cat.Show(CatView.Mood.Want, 1.8f);
        else return;
        cat.Hop();
    }

    /// <summary>合成でできたお菓子が注文の品なら、カウンターに置かずに届ける</summary>
    public bool TryDeliver(SweetData made, Vector3 position)
    {
        lastAction = Time.time;
        if (Current == Partner) return PartnerMode.Instance.TryDeliver(made, position);
        if (Stage == null || GameManager.Instance.IsGameOver) return false;
        int i = Array.FindIndex(Stage.orders, o => o.tier == made.tier);
        if (i < 0 || left[i] == 0) return false;
        left[i]--;
        cat.Show(CatView.Mood.Want, 1.6f);
        cat.Hop();
        StartCoroutine(Fly(made, position, i));
        if (left.All(n => n == 0)) GameManager.Instance.End(true, Words.Clear);
        return true;
    }

    /// <summary>できた場所でふくらみ、少し見せてから、猫の口へ飛んでいく</summary>
    public IEnumerator Fly(SweetData made, Vector3 position, int slot)
    {
        var icon = new GameObject("Delivery").AddComponent<RawImage>();
        icon.raycastTarget = false;
        SetIcon(icon, made);
        var fx = UiFx.Instance;
        var halo = new GameObject("DeliveryRays").AddComponent<Image>();
        halo.raycastTarget = false;
        halo.sprite = fx.rays;
        halo.rectTransform.SetParent(fx.back, false);
        halo.rectTransform.SetAsFirstSibling();
        var rt = icon.rectTransform;
        rt.SetParent(flyLayer, false);

        Camera cam = Camera.main;
        var art = made.prefab.GetComponentInChildren<SweetFace>();
        float board = art.transform.localScale.x * IconCrop(art) * made.radius * 2f;
        Vector2 From() => fx.FromWorld(position, cam);
        float nextTrail = 0f;
        float Size() => (cam.WorldToViewportPoint(position + cam.transform.up * board).y - cam.WorldToViewportPoint(position).y) * flyLayer.rect.height;

        for (float t = 0f; t < 0.55f; t += Time.deltaTime)
        {
            float k = t / 0.55f;
            Place(From(), Size() * (0.75f + 0.25f * k + 0.25f * Mathf.Sin(k * Mathf.PI)));
            yield return null;
        }
        const float end = 56f;
        for (float t = 0f; t < 0.55f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.55f);
            Vector2 to = flyLayer.InverseTransformPoint(cat.Mouth);
            Place(Vector2.Lerp(From(), to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 90f), Mathf.Lerp(Size(), end, k));
            yield return null;
        }
        Destroy(icon.gameObject);
        Destroy(halo.gameObject);
        fx.Burst(flyLayer.InverseTransformPoint(cat.Mouth), 18, 620f, 62f);
        cat.Show(CatView.Mood.Eat, 1.0f);
        if (GameManager.Instance.Cleared) cat.mood = CatView.Mood.Happy;
        SoundPlayer.Eat();
        shown[slot]--;
        ShowSlot(slot);
        SoundPlayer.Deliver();
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            slots[slot].root.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(t / 0.25f * Mathf.PI));
            yield return null;
        }
        slots[slot].root.localScale = Vector3.one;

        void Place(Vector2 at, float s)
        {
            rt.localPosition = at;
            rt.sizeDelta = new Vector2(s, s);
            halo.rectTransform.localPosition = at;
            halo.rectTransform.sizeDelta = Vector2.one * (s * 2.7f);
            halo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 90f);
            halo.color = new Color(1f, 0.90f, 0.50f, 0.9f);
            if (Time.time > nextTrail)
            {
                nextTrail = Time.time + 0.03f;
                fx.Trail(at, s);
            }
        }
    }

    /// <summary>GameManager から、終わったときに 1 回だけ呼ばれる</summary>
    public void ShowResult(bool cleared, string title, int score)
    {
        encore.Cancel();
        StartCoroutine(Finish(cleared, title, score));
    }

    /// <summary>まだ届けていない注文</summary>
    public IEnumerable<(int tier, int count)> Missing() => Stage.orders.Select((o, i) => (o.tier, count: left[i])).Where(o => o.count > 0);

    /// <summary>投げる数を、1 つずつ数えながらふやす（「もうちょっと！」で続けるとき）</summary>
    public IEnumerator AddThrows(int count)
    {
        var fx = UiFx.Instance;
        RectTransform card = (RectTransform)throwsCard.transform;
        for (int i = 0; i < count; i++)
        {
            ThrowsLeft++;
            ShowThrows();
            SoundPlayer.Star();
            fx.Burst(fx.FromUi(throwsText.rectTransform), 6, 420f, 44f);
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                card.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(t / 0.16f * Mathf.PI));
                yield return null;
            }
            card.localScale = Vector3.one;
        }
        lastAction = Time.time;
    }

    /// <summary>くるくるお皿の、のこり +1。使った数も 1 つ減るので、星もとりやすくなる</summary>
    public void GiveThrow()
    {
        if (Stage == null || GameManager.Instance.IsGameOver) return;
        ThrowsLeft++;
        Used = Mathf.Max(0, Used - 1);
        refunded = true;
        ShowThrows();
        StartCoroutine(PopIn((RectTransform)throwsCard.transform));
        items.spawner.OnThrowGiven();
    }

    // エンドレスは一番大きく育ったお菓子、ステージは届けられなかった注文を見せる（次はこうしよう、と思えるように）
    private void FillResultBox()
    {
        var made = MergeSystem.Instance;
        foreach (var heart in PartnerMode.Instance.resultHearts) heart.gameObject.SetActive(Current == Partner);
        if (Current == Partner)
        {
            foreach (var s in resultSlots) s.root.gameObject.SetActive(false);
            PartnerMode.Instance.FillResult();
            return;
        }
        if (Current == Timed)
        {
            foreach (var s in resultSlots) s.root.gameObject.SetActive(false);
            TimeAttack.Instance.FillResult(GameManager.Instance.Score);
            return;
        }
        bool tomorrow = GameManager.Instance.Cleared; // 日替わりをクリアした: あしたの予告
        int next = DailyMenu.Playing + 1;
        resultBoxTitle.text = tomorrow ? $"{DailyMenu.Tomorrow}{DailyMenu.Name(next)}！" : Stage == null ? "いちばん大きなお菓子" : "あとこれだけ！";
        resultBoxName.text = tomorrow ? DailyMenu.Bye : Stage != null ? "" : made.Parties > 0 ? $"パーティー{made.Parties}回！" : made.tiers[made.Biggest - 1].displayName;
        var items = tomorrow ? DailyMenu.Stage(next).orders
            : Stage == null ? new[] { (tier: made.Biggest, count: 0) }
            : Missing().ToArray();
        for (int i = 0; i < resultSlots.Length; i++)
        {
            Slot s = resultSlots[i];
            s.root.gameObject.SetActive(i < items.Length);
            if (i >= items.Length) continue;
            s.root.anchoredPosition = new Vector2((i - (items.Length - 1) * 0.5f) * (tomorrow ? 210f : 280f), Stage == null || tomorrow ? -4f : -34f);
            s.icon.rectTransform.anchoredPosition = new Vector2(Stage == null || tomorrow ? 0f : -50f, 0f);
            SetIcon(s.icon, made.tiers[items[i].tier - 1]);
            s.count.gameObject.SetActive(Stage != null && !tomorrow);
            s.count.text = $"×{items[i].count}";
        }
    }

    private IEnumerator CountScore(int score, bool record)
    {
        const float sec = 0.8f;
        string unit = Current == Partner ? "個" : "";
        for (float t = 0f; t < sec; t += Time.deltaTime)
        {
            float k = 1f - t / sec;
            resultScore.text = $"{score * (1f - k * k * k):N0}{unit}";
            yield return null;
        }
        resultScore.text = $"{score:N0}{unit}";
        if (record)
        {
            resultRays.gameObject.SetActive(true);
            StartCoroutine(SpinRays());
            StartCoroutine(UiFx.Instance.Confetti(2.6f));
            SoundPlayer.Clear();
            resultCats[1].Hop();
        }
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            resultScore.transform.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(t / 0.3f * Mathf.PI));
            yield return null;
        }
        resultScore.transform.localScale = Vector3.one;
    }

    // 結果を見せてから、たまったチョコがあれば箱に入れる
    private IEnumerator Finish(bool cleared, string title, int score)
    {
        yield return Result(cleared, title, score);
        if (!ChocoBox.Calling) yield break;
        yield return new WaitForSeconds(0.5f);
        while (shops.panel.activeSelf || items.giftPanel.activeSelf || PartnerMode.Instance.book.panel.activeSelf) yield return null;
        ChocoBox.Instance.Open();
    }

    private IEnumerator Result(bool cleared, string title, int score)
    {
        int stars = 0;
        bool daily = Current == Daily;
        if (cleared)
        {
            stars = Stage.Stars(Used);
            if (!daily)
            {
                Items.AddStars(stars);
                Progress.SaveStars(Current, stars);
            }
        }
        bool gift = daily && cleared && !DailyMenu.Cleared(DailyMenu.Playing); // 日替わりは、星のかわりに 1 日 1 つのプレゼント
        if (gift) DailyMenu.SetCleared(DailyMenu.Playing);
        bool partner = Current == Partner;
        bool timed = Current == Timed;
        int best = partner ? PartnerMode.Instance.BestBefore : timed ? TimeAttack.Best : Progress.Best;
        if (partner)
        {
            score = PartnerMode.Instance.Served;
            title = PartnerMode.Over;
        }
        bool record = Freeplay && score > best;
        if (Current == Endless) Progress.SaveBest(score);
        if (timed) TimeAttack.SaveBest(score);

        bool review = cleared && !daily && stars == 3 && ReviewAsk.Due && !ChocoBox.Calling;
        if (review) ReviewAsk.Prepare();

        if (Stage != null && !cleared) cat.Set(Stage.cat, CatView.Mood.Sad);
        yield return new WaitForSeconds(cleared ? 2.3f : 0.8f); // 猫が食べるところ、または越えたところを見せてから
        bool party = cleared && Stage.party;
        if (party) yield return Party();
        resultPanel.SetActive(true);
        cat.gameObject.SetActive(false);
        resultTitle.text = party ? Words.Party : title;
        for (int i = 0; i < resultCats.Length; i++)
        {
            resultCats[i].gameObject.SetActive(party || i == 1);
            resultCats[i].Set(party ? i : Stage != null ? Stage.cat : partner ? PartnerMode.Cat : timed ? TimeAttack.Instance.Cat : 0, cleared || record || (timed && TimeAttack.Medals(score) > 0) ? CatView.Mood.Happy : Freeplay ? CatView.Mood.Wait : CatView.Mood.Sad);
            if (cleared || record) resultCats[i].Hop();
        }
        SoundPlayer.Meow();
        resultMenuLabel.text = MenuLabel;
        nextButton.SetActive(cleared && Current < Stages.All.Length && Stages.IsOpen(Stages.Page(Current + 1)));
        resultInfo.rectTransform.anchoredPosition = new Vector2(0f, nextButton.activeSelf ? 242f : cleared && !daily ? 180f : Stage != null ? 246f : 296f);
        resultGauge.gameObject.SetActive(cleared && !daily);
        ((RectTransform)resultGauge.transform).anchoredPosition = new Vector2(0f, nextButton.activeSelf ? 86f : 10f);
        if (cleared && !daily) resultGauge.Show(Items.Gauge - stars);
        foreach (var s in resultStars) s.gameObject.SetActive(Stage != null);
        SetStars(resultStars, 0);
        resultInfo.text = Freeplay
            ? record ? "新記録！" : $"{Words.Best} {best:N0}{(partner ? "個" : "")}"
            : cleared ? $"{Used}投{(refunded ? "分で" : "で")}クリア！" + (daily ? "" : $"\n{Advice(stars)}") : "おなかすいたにゃ…";
        if (record) resultInfo.color = new Color(0.92f, 0.35f, 0.45f);
        resultScore.gameObject.SetActive(Freeplay);
        resultScore.text = partner ? "0個" : "0";
        resultBox.SetActive(!cleared || daily);
        if (resultBox.activeSelf) FillResultBox();
        resultRays.gameObject.SetActive(cleared);
        StartCoroutine(PopIn(resultCard));
        if (Freeplay) yield return CountScore(score, record);
        if (timed) yield return TimeAttack.Instance.PresentMedals(score);
        if (partner) yield return PartnerMode.Instance.GrowBond(items);
        if (!cleared) yield break;
        StartCoroutine(SpinRays());
        StartCoroutine(UiFx.Instance.Confetti(2.6f));

        SoundPlayer.Clear();
        for (int i = 0; i < stars; i++)
        {
            yield return new WaitForSeconds(0.25f);
            resultStars[i].sprite = starOn;
            UiFx.Instance.Burst(UiFx.Instance.FromUi(resultStars[i].rectTransform), 12, 560f, 58f);
            for (float t = 0f; t < 0.22f; t += Time.deltaTime)
            {
                resultStars[i].transform.localScale = Vector3.one * (1f + 0.6f * Mathf.Sin(t / 0.22f * Mathf.PI));
                yield return null;
            }
            resultStars[i].transform.localScale = Vector3.one;
        }
        foreach (var c in resultCats) c.Hop();
        if (!daily)
        {
            yield return items.Fill(resultGauge, stars);
            if (!Shops.News && !review) yield break;
            yield return new WaitForSeconds(0.5f);
            if (Shops.News) shops.Open(); // お知らせが重なるときは、評価のお願いは次の機会にする
            else ReviewAsk.Ask();
        }
        else if (gift)
        {
            yield return new WaitForSeconds(0.5f);
            yield return items.Present();
        }
    }

    /// <summary>背景の絵の中の、奥のケーキの中心</summary>
    public static Vector3 BackCake(Camera cam) => cam.transform.Find("Backdrop").TransformPoint(0f, 0.25f / CameraFit.BackdropMargin, 0f);

    // 奥のケーキのまわりで光がはじけ、紙ふぶきが降る
    private IEnumerator Party(bool chord = true)
    {
        var fx = UiFx.Instance;
        Camera cam = Camera.main;
        Vector2 cake = fx.FromWorld(BackCake(cam), cam);
        var halo = new GameObject("PartyRays").AddComponent<Image>();
        halo.raycastTarget = false;
        halo.sprite = fx.rays;
        halo.rectTransform.SetParent(fx.back, false);
        halo.rectTransform.SetAsFirstSibling();
        halo.rectTransform.localPosition = cake;
        StartCoroutine(fx.Confetti(3.2f));
        if (chord) SoundPlayer.Merge(MergeSystem.Instance.tiers.Length);
        float next = 0f;
        for (float t = 0f; t < 3.2f; t += Time.deltaTime)
        {
            halo.rectTransform.sizeDelta = Vector2.one * (1300f * UiFx.Overshoot(t / 0.5f));
            halo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 40f);
            halo.color = new Color(1f, 0.90f, 0.55f, 0.6f * Mathf.Clamp01((3.2f - t) * 2f));
            if (t >= next)
            {
                next = t + 0.32f;
                fx.Burst(cake + Vector2.Scale(UnityEngine.Random.insideUnitCircle, new Vector2(330f, 190f)), 14, 640f, 64f);
                cat.Hop();
            }
            yield return null;
        }
        Destroy(halo.gameObject);
    }

    /// <summary>エンドレスで、一番大きいケーキが奥のケーキに届いた。遊びは止めずにお祝いする</summary>
    public void CelebrateFinale(int score)
    {
        var fx = UiFx.Instance;
        Vector2 cake = fx.FromWorld(BackCake(Camera.main), Camera.main), at = cake + Vector2.down * 560f;
        StartCoroutine(Party(false));
        StartCoroutine(FinaleCats(cake, at));
        SoundPlayer.OpenBox();
        fx.Burst(cake, 24, 760f, 66f);
        fx.Shout(Current == Partner ? "パーティー！" : $"パーティー！\n+{score:N0}", at + Vector2.up * 245f, 2.6f);
    }

    // 奥のケーキから弧を描いてカウンターに飛び降り、何度か跳ねてから、ぽんっと消える
    private IEnumerator FinaleCats(Vector2 from, Vector2 at)
    {
        SoundPlayer.Meow();
        foreach (int i in new[] { 0, 2, 1 }) // まん中の 1 ぴきは、いちばん手前
        {
            finaleCats[i].gameObject.SetActive(true);
            finaleCats[i].Set(i, CatView.Mood.Happy);
            finaleCats[i].transform.SetParent(UiFx.Instance.front, false); // 光の筋より手前
        }
        const float fly = 0.5f, stay = 2.6f, leave = 0.22f;
        float hop = fly;
        bool fanfare = false;
        for (float t = 0f; t < stay + leave && !GameManager.Instance.IsGameOver; t += Time.deltaTime)
        {
            for (int i = 0; i < finaleCats.Length; i++)
            {
                float k = Mathf.Clamp01(t / fly), gone = Mathf.Clamp01((t - stay) / leave);
                Vector2 to = at + new Vector2((i - 1) * 255f, i == 1 ? -190f : -130f);
                var rt = (RectTransform)finaleCats[i].transform;
                rt.anchoredPosition = Vector2.Lerp(from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 200f);
                rt.localScale = Vector3.one * (UiFx.Overshoot(k) * (1f - gone));
            }
            if (t >= hop)
            {
                hop += 0.7f;
                foreach (var c in finaleCats) c.Hop();
            }
            if (!fanfare && t > 0.25f)
            {
                fanfare = true;
                SoundPlayer.Clear();
            }
            yield return null;
        }
        foreach (var c in finaleCats) c.gameObject.SetActive(false);
    }

    // 次の星まで、あと何投へらせばよいか
    private string Advice(int stars) =>
        stars >= 3 ? "パーフェクト！" : $"あと{Used - (stars == 2 ? Stage.star3 : Stage.star2)}投減らすと星{stars + 1}つ";

    private IEnumerator SpinRays()
    {
        while (true)
        {
            resultRays.Rotate(0f, 0f, -22f * Time.deltaTime);
            yield return null;
        }
    }

    // ---- ステージ選択 ----
    private static int page = -1; // いま見ているページ。遊んだステージのページを覚えておく

    private void OpenSelect()
    {
        int last = Stages.PageStars.Length - 1;
        while (!Stages.IsOpen(last)) last--;
        if (page < 0) // 起動して最初は、まだクリアしていないステージがあるページ
        {
            int next = 1;
            while (next < Stages.All.Length && Progress.Stars(next) > 0) next++;
            page = Mathf.Min(Stages.Page(next), last);
        }
        int seen = Progress.Load("page_seen");
        if (last > seen)
        {
            Progress.Save("page_seen", last);
            page = last;
            StartCoroutine(Celebrate(tabs[last]));
        }
        page = Mathf.Min(page, last);
        ShowPage();
    }

    // 新しいページが開いた
    private static IEnumerator Celebrate(Tab tab)
    {
        yield return new WaitForSeconds(0.35f);
        SoundPlayer.OpenBox();
        UiFx.Instance.Burst(UiFx.Instance.FromUi(tab.root), 22, 620f, 60f);
        yield return PopIn(tab.root);
    }

    /// <summary>ページの見出しを押した。まだ開いていなければ、首を振るだけ</summary>
    public void SelectPage(int index)
    {
        if (!Stages.IsOpen(index))
        {
            UiSound.Play(UiSound.Kind.Nope);
            StartCoroutine(Shake(tabs[index].root));
            return;
        }
        UiSound.Play(UiSound.Kind.Tap);
        if (page == index) return;
        page = index;
        ShowPage();
        for (int i = 0; i < tiles.Length; i++) StartCoroutine(PopIn((RectTransform)tiles[i].root.transform));
    }

    public static IEnumerator Shake(RectTransform tab)
    {
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            tab.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 50f) * 5f * (1f - t / 0.35f));
            yield return null;
        }
        tab.localRotation = Quaternion.identity;
    }

    private void ShowPage()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool open = Stages.IsOpen(i);
            tabs[i].art.sprite = !open ? tabLocked : i == page ? tabOn : tabOff;
            tabs[i].label.gameObject.SetActive(open);
            tabs[i].locked.SetActive(!open);
            bool soon = !open && Stages.IsOpen(i - 1); // 次に開くページだけ、あといくつかを出す
            tabs[i].star.SetActive(soon);
            tabs[i].need.gameObject.SetActive(soon);
            tabs[i].need.text = $"あと{Stages.PageStars[i] - Progress.TotalStars}";
            tabs[i].padlock.anchoredPosition = new Vector2(soon ? -0.36f * tabs[i].root.sizeDelta.x : 0f, tabs[i].padlock.anchoredPosition.y);
        }
        for (int i = 0; i < tiles.Length; i++)
        {
            int stage = page * Stages.PerPage + i + 1;
            var orders = Stages.All[stage - 1].orders;
            Tile tile = tiles[i];
            tile.root.name = $"Stage{stage}";
            tile.label.text = stage.ToString();
            SetStars(tile.stars, Progress.Stars(stage));
            for (int k = 0; k < tile.icons.Length; k++)
            {
                tile.icons[k].gameObject.SetActive(k < orders.Length);
                if (k >= orders.Length) continue;
                SetIcon(tile.icons[k], MergeSystem.Instance.tiers[orders[k].tier - 1]);
                bool two = orders.Length > 1, tight = two && orders.Any(o => o.count > 1); // 2 品のときは、数が となりの絵に重ならないように詰める
                tile.icons[k].rectTransform.anchoredPosition = new Vector2(!two ? (orders[k].count > 1 ? -22f : 0f) : tight ? (k == 0 ? -68f : 68f) : k * 114f - 57f, 2f);
                tile.icons[k].rectTransform.sizeDelta = Vector2.one * (!two ? 128f : tight ? 90f : 112f);
                tile.counts[k].text = orders[k].count > 1 ? $"×{orders[k].count}" : "";
                tile.counts[k].rectTransform.anchoredPosition = new Vector2(tight ? 68f : 58f, tight ? -8f : 2f);
            }
        }
    }

    /// <summary>ステージの升目を押した。index = ページの中での順番（0 から）</summary>
    public void PlayTile(int index) => Play(page * Stages.PerPage + index + 1);

    // ---- ボタン ----
    public void Play(int stage)
    {
        showIntro = true;
        Go(stage);
    }

    public void NextStage() => Play(Mathf.Min(Current + 1, Stages.All.Length));

    public void StartStage()
    {
        introPanel.SetActive(false);
        cat.gameObject.SetActive(true);
        cat.Hop();
        FindFirstObjectByType<SweetSpawner>().Begin();
    }

    public void Retry() => Go(Current);
    /// <summary>ステージ選択へ。パートナーモードからは相方を選ぶ画面へ、日替わりからはタイトルへ</summary>
    public void ToSelect()
    {
        if (Current == Partner) TitleView.ChoosePartner = true;
        Go(Current is Partner or Daily ? Title : Select);
    }

    /// <summary>相方の猫を選んで始める</summary>
    public void PlayPartner(int coat)
    {
        PartnerMode.Cat = coat;
        Go(Partner);
    }

    /// <summary>日替わりの「今日のおやつ」を始める</summary>
    public void PlayDaily()
    {
        DailyMenu.Begin();
        Play(Daily);
    }

    public void ToTitle() => Go(Title);

    private static void Go(int stage)
    {
        if (stage is > 0 and < Partner) page = Stages.Page(stage);
        Current = stage;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---- 表示 ----
    private void ShowSlot(int i)
    {
        slots[i].count.text = $"×{shown[i]}";
        slots[i].count.gameObject.SetActive(shown[i] > 0);
        slots[i].check.SetActive(shown[i] == 0);
    }

    /// <summary>注文カードを、このお菓子 1 つにする（パートナーモード）</summary>
    public void ShowOrder(string title, SweetData sweet)
    {
        orderTitle.text = title;
        shown = new[] { 1 };
        for (int i = 0; i < slots.Length; i++) slots[i].root.gameObject.SetActive(i == 0);
        slots[0].root.anchoredPosition = Vector2.zero;
        SetIcon(slots[0].icon, sweet);
        ShowSlot(0);
        StartCoroutine(PopIn(slots[0].root));
    }

    public void ShowThrowsLeft(int count)
    {
        throwsText.text = count.ToString();
        if (cat.mood == CatView.Mood.Wait && count <= 3) cat.mood = CatView.Mood.Sad; // もう少ししか投げられない
        throwsText.color = count <= 3 ? new Color(0.90f, 0.27f, 0.30f) : new Color(0.29f, 0.16f, 0.09f);
    }

    private void ShowThrows()
    {
        ShowThrowsLeft(ThrowsLeft);
        // 次の 1 投でクリアしたときにもらえる星。条件を過ぎたら 1 つずつ消える
        int stars = Stage.Stars(Used + 1);
        if (stars == liveCount) return;
        int changed = Mathf.Min(stars, liveCount);
        liveCount = stars;
        SetStars(liveStars, stars);
        StartCoroutine(PopIn(liveStars[changed].rectTransform));
    }

    private void SetStars(Image[] images, int count)
    {
        for (int i = 0; i < images.Length; i++) images[i].sprite = i < count ? starOn : starOff;
    }

    // 絵の板のうち、お菓子が入っている範囲の割合。背の高いお菓子の板は余白が大きいので、切り取って大きさをそろえる
    private static float IconCrop(SweetFace art) =>
        Mathf.Min(1f, 1.1f * Mathf.Max(1f, art.spriteTop + SweetFace.SpriteFoot) / art.transform.localScale.x);

    /// <summary>お菓子の絵（表情アトラスの「通常」のマス）を UI に出す</summary>
    public static void SetIcon(RawImage image, SweetData data)
    {
        var art = data.prefab.GetComponentInChildren<SweetFace>();
        float crop = IconCrop(art);
        float middle = 0.5f + (art.spriteTop - SweetFace.SpriteFoot) * 0.5f / art.transform.localScale.x;
        float bottom = Mathf.Clamp(middle - crop * 0.5f, 0f, 1f - crop);
        image.texture = art.spriteVariants[0];
        image.uvRect = new Rect((1f - crop) * 0.25f, 0.5f + bottom * 0.5f, crop * 0.5f, crop * 0.5f);
    }
}
