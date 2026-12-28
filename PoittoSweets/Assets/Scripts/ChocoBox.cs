using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「チョコの箱」（バレンタイン）。遊んでいる間はハートのチョコが右上の札へ飛んでいき、1 マス分たまると、結果の画面かタイトルで箱に 1 粒ずつ入れる。
/// たまり方とごほうびの決まりは Valentine。絵は ArtSource/scripts/render_choco.py。
/// </summary>
public class ChocoBox : MonoBehaviour
{
    [Serializable]
    public class Prize
    {
        public RectTransform root;
        public CanvasGroup content;
        public GameObject check;
    }

    public GameObject panel;
    public RectTransform card;
    public CatView cat;
    public TextMeshProUGUI note, left;
    [Tooltip("箱に入る 12 粒。左上から横に")]
    public Image[] chocos;
    [Tooltip("1 段ごとのごほうび。Valentine.Reward の順")]
    public Prize[] prizes;
    [Tooltip("次の 1 粒までのメーター。まるい棒を、この幅で切り取る")]
    public RectTransform gauge;
    public float gaugeWidth;
    public GameObject ok;
    public ItemBar items;
    public ShopPicker shops;
    public StoryBook book;

    [Header("タイトルのボタン")]
    public RectTransform button;
    public GameObject mark;
    public TextMeshProUGUI count;

    [Header("遊んでいる間の札")]
    public RectTransform pill;
    public RectTransform pillHeart, pillGauge;
    public float pillWidth;
    public Image pillIcon;
    public Sprite heart;

    public static ChocoBox Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        panel.SetActive(false);
        pill.gameObject.SetActive(false);
    }

    private void Start() => ShowButton();

    /// <summary>はじめて遊ぶ人には、まだ見せない（ステージだけを見せる）</summary>
    private static bool Hidden => Tutorial.FirstTime;
    private static bool Due => !Hidden && (Valentine.News || Valentine.Fresh);
    /// <summary>ひとりでに開いて知らせることがある。自動テストでは、調べるときだけ</summary>
    public static bool Calling => Due && (Announce || !Application.isBatchMode);
    public static bool Announce;

    private void ShowButton()
    {
        button.gameObject.SetActive(Valentine.Visible && !Hidden);
        mark.SetActive(Due || (Valentine.Soon && Valentine.Seen < 1));
        count.text = Valentine.Soon ? "2/1〜" : $"{Valentine.Shown}/{Valentine.Cells}";
    }

    private float nextLook;

    private void Update()
    {
        // 開いたまま日付が変わったとき
        if (StageFlow.Current == StageFlow.Title && Time.time > nextLook)
        {
            nextLook = Time.time + 1f;
            ShowButton();
        }
        if (!button.gameObject.activeInHierarchy) return;
        float t = Time.time % 3.1f, shake = mark.activeSelf && t < 0.7f ? Mathf.Sin(t * 38f) * Mathf.Sin(t / 0.7f * Mathf.PI) : 0f;
        button.localRotation = Quaternion.Euler(0f, 0f, shake * 8f);
    }

    // ---- 箱の画面 ----
    public void Open()
    {
        int before = Valentine.Shown, now = Valentine.Filled;
        bool fresh = Valentine.Fresh;
        for (int i = 0; i < chocos.Length; i++)
        {
            chocos[i].gameObject.SetActive(i < before);
            chocos[i].rectTransform.localScale = Vector3.one;
        }
        for (int r = 0; r < prizes.Length; r++) ShowPrize(r, before >= (r + 1) * Valentine.PerRow);
        note.transform.localScale = ok.transform.localScale = Vector3.one;
        cat.Set(now % Stages.CatNames.Length, CatView.Mood.Happy);
        panel.SetActive(true);
        cat.Hop();
        SoundPlayer.Meow();
        StartCoroutine(StageFlow.PopIn(card));

        // 途中で閉じられてもよいように、先に記録して、ごほうびも渡しておく
        Valentine.Seen = Mathf.Max(Valentine.Seen, Valentine.Soon ? 1 : 2);
        if (now > before)
        {
            Valentine.Shown = now;
            for (int r = 0; r < prizes.Length; r++)
                if (before < (r + 1) * Valentine.PerRow && Valentine.Has((Valentine.Reward)r)) Give((Valentine.Reward)r);
            items.Refresh();
        }
        ShowButton();
        ok.SetActive(now == before);
        if (now == before)
        {
            Rest(fresh);
            return;
        }
        note.text = Valentine.About;
        Gauge(gauge, gaugeWidth, 1f);
        left.text = "";
        StartCoroutine(Fill(before, now));
    }

    private static void Give(Valentine.Reward reward)
    {
        if (reward == Valentine.Reward.Rainbow) Items.Give(Items.Kind.Rainbow);
        if (reward == Valentine.Reward.Paw) Items.Give(Items.Kind.Paw);
    }

    public void Close()
    {
        StopAllCoroutines();
        panel.SetActive(false);
        if (Shops.News) shops.Open(); // 箱がいっぱいになって、お店が開いた
    }

    // 動きが落ち着いたときの、メーターとことば
    private void Rest(bool fresh)
    {
        int need = Valentine.PerCell - Valentine.Points % Valentine.PerCell;
        bool wait = Valentine.On && !Valentine.Full;
        Gauge(gauge, gaugeWidth, Valentine.Full ? 1f : 1f - need / (float)Valentine.PerCell);
        left.text = Valentine.Full ? $"{Valentine.Cells}/{Valentine.Cells}" : $"{Valentine.PerCell - need}/{Valentine.PerCell}";
        note.text = Valentine.Soon ? Valentine.Teaser : Valentine.Full ? Valentine.Done : !wait ? Valentine.Over : fresh ? Valentine.About : Valentine.Until + string.Format(Valentine.Next, need);
    }

    private static void Gauge(RectTransform gauge, float width, float k) => gauge.sizeDelta = new Vector2(width * Mathf.Clamp01(k), gauge.sizeDelta.y);

    private void ShowPrize(int row, bool got)
    {
        prizes[row].check.SetActive(got);
        prizes[row].content.alpha = got ? 0.45f : 1f;
        prizes[row].root.localScale = Vector3.one;
    }

    // 上から 1 粒ずつ、紙カップにぽとんと入れる
    private IEnumerator Fill(int from, int to)
    {
        var fx = UiFx.Instance;
        yield return new WaitForSeconds(0.65f);
        for (int i = from; i < to; i++)
        {
            RectTransform choco = chocos[i].rectTransform;
            Vector2 home = choco.anchoredPosition;
            chocos[i].gameObject.SetActive(true);
            choco.SetAsLastSibling();
            for (float t = 0f; t < 0.34f; t += Time.deltaTime)
            {
                float k = t / 0.34f;
                choco.anchoredPosition = home + Vector2.up * (320f * (1f - k * k));
                choco.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, k);
                yield return null;
            }
            choco.anchoredPosition = home;
            SoundPlayer.ChocoIn(i % Valentine.PerRow);
            fx.Burst(fx.FromUi(choco), 8, 380f, 40f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                float k = Mathf.Exp(-t * 12f) * Mathf.Cos(t * 34f) * 0.16f;
                choco.localScale = new Vector3(1f + k, 1f - k, 1f);
                yield return null;
            }
            choco.localScale = Vector3.one;
            if ((i + 1) % Valentine.PerRow == 0) yield return Win(i / Valentine.PerRow);
        }
        if (to == Valentine.Cells)
        {
            left.text = $"{to}/{Valentine.Cells}";
            SoundPlayer.Clear();
            StartCoroutine(fx.Confetti(2.6f));
            foreach (Image c in chocos)
            {
                fx.Trail(fx.FromUi(c.rectTransform), 130f);
                yield return null;
            }
        }
        else if (to % Valentine.PerRow != 0) Rest(false);
        ok.SetActive(true);
        yield return StageFlow.PopIn((RectTransform)ok.transform);
        yield return new WaitForSeconds(2.2f);
        if (to < Valentine.Cells) Rest(false);
    }

    // 1 段そろった
    private IEnumerator Win(int row)
    {
        var fx = UiFx.Instance;
        yield return new WaitForSeconds(0.15f);
        ShowPrize(row, true);
        SoundPlayer.OpenBox();
        SoundPlayer.Star();
        SoundPlayer.Meow();
        fx.Burst(fx.FromUi(prizes[row].root), 20, 640f, 58f);
        cat.Hop();
        note.text = (Valentine.Reward)row switch
        {
            Valentine.Reward.Rainbow => Items.Info[(int)Items.Kind.Rainbow].name + Valentine.Got,
            Valentine.Reward.Paw => Items.Info[(int)Items.Kind.Paw].name + Valentine.Got,
            Valentine.Reward.Story => Valentine.GotStory,
            _ => Valentine.GotShop,
        };
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            prizes[row].root.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(Mathf.Min(1f, t / 0.3f) * Mathf.PI));
            note.transform.localScale = Vector3.one * UiFx.Overshoot(t / 0.3f);
            yield return null;
        }
        prizes[row].root.localScale = note.transform.localScale = Vector3.one;
        yield return new WaitForSeconds(0.5f);
    }

    /// <summary>ごほうびの絵を押した。もらってあれば、お話はその場で読め、お店はお店選びへ</summary>
    public void Touch(int row)
    {
        var reward = (Valentine.Reward)row;
        if (!ok.activeSelf || !Valentine.Has(reward) || reward is Valentine.Reward.Rainbow or Valentine.Reward.Paw)
        {
            UiSound.Play(UiSound.Kind.Nope);
            StartCoroutine(StageFlow.Shake(prizes[row].root));
            return;
        }
        UiSound.Play(UiSound.Kind.Go);
        if (reward == Valentine.Reward.Story) book.Read(Stories.Secret);
        else
        {
            StopAllCoroutines();
            panel.SetActive(false);
            shops.Open();
        }
    }

    // ---- 遊んでいる間 ----
    private int flying, shownPoints;
    private float pillUntil, bumped;
    private bool filled; // 1 マス分たまって、チョコを見せている間
    private Coroutine showing;

    /// <summary>お菓子ができた。チョコのお菓子なら、ハートのチョコがたまる</summary>
    public void Collect(int tier, Vector3 world)
    {
        int worth = Valentine.Worth(tier);
        if (worth == 0 || !Valentine.On || Valentine.Full) return;
        int before = Valentine.Points;
        Valentine.Points = before + worth;
        if (Hidden || UiFx.Instance == null) return;
        if (showing == null)
        {
            shownPoints = before;
            showing = StartCoroutine(ShowPill());
        }
        int hearts = Mathf.Min(worth, 4);
        flying += hearts;
        Vector2 at = UiFx.Instance.FromWorld(world, Camera.main);
        for (int i = 0; i < hearts; i++) StartCoroutine(FlyHeart(at, i, worth * (i + 1) / hearts - worth * i / hearts));
    }

    private IEnumerator ShowPill()
    {
        pill.gameObject.SetActive(true);
        pillIcon.sprite = heart;
        Gauge(pillGauge, pillWidth, shownPoints % Valentine.PerCell / (float)Valentine.PerCell);
        filled = false;
        pillHeart.localScale = Vector3.one;
        pillUntil = Time.time + 1.6f;
        for (float t = 0f; t < 0.28f; t += Time.deltaTime)
        {
            pill.localScale = Vector3.one * UiFx.Overshoot(t / 0.28f);
            yield return null;
        }
        while (flying > 0 || Time.time < pillUntil)
        {
            pill.localScale = Vector3.one * (1f + 0.10f * Mathf.Exp((bumped - Time.time) * 9f)); // 入るたびに、ぷくっとする
            yield return null;
        }
        for (float t = 0f; t < 0.16f; t += Time.deltaTime)
        {
            pill.localScale = Vector3.one * (1f - t / 0.16f);
            yield return null;
        }
        pill.gameObject.SetActive(false);
        showing = null;
    }

    private IEnumerator FlyHeart(Vector2 from, int order, int worth)
    {
        var fx = UiFx.Instance;
        var image = new GameObject("ChocoHeart").AddComponent<Image>();
        image.raycastTarget = false;
        image.sprite = heart;
        var rt = image.rectTransform;
        rt.SetParent(fx.front, false);
        rt.sizeDelta = Vector2.zero;
        Vector2 out_ = from + (Vector2)(Quaternion.Euler(0f, 0f, order * 90f + UnityEngine.Random.Range(-20f, 20f)) * Vector2.up * 90f);
        yield return new WaitForSeconds(order * 0.07f);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) // できたお菓子から、ぽんっと出る
        {
            float k = t / 0.3f;
            rt.localPosition = Vector2.Lerp(from, out_, k * (2f - k));
            rt.sizeDelta = Vector2.one * (88f * UiFx.Overshoot(k));
            yield return null;
        }
        float turn = UnityEngine.Random.value < 0.5f ? -1f : 1f, trail = 0f;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f, ease = k * k * (3f - 2f * k);
            Vector2 to = fx.FromUi(pillHeart);
            Vector2 at = Vector2.Lerp(out_, to, ease) + Vector2.left * (Mathf.Sin(k * Mathf.PI) * 70f);
            rt.localPosition = at;
            rt.localRotation = Quaternion.Euler(0f, 0f, turn * 24f * Mathf.Sin(k * Mathf.PI));
            rt.sizeDelta = Vector2.one * Mathf.Lerp(88f, 60f, k);
            if (t >= trail)
            {
                trail = t + 0.07f;
                fx.Trail(at, 70f);
            }
            yield return null;
        }
        Destroy(image.gameObject);
        flying--;
        int old = shownPoints;
        shownPoints += worth;
        pillUntil = Mathf.Max(pillUntil, Time.time + 1.6f);
        bumped = Time.time;
        int cell = shownPoints / Valentine.PerCell;
        bool done = cell > old / Valentine.PerCell && cell <= Valentine.Cells;
        if (done || !filled) Gauge(pillGauge, pillWidth, done ? 1f : shownPoints % Valentine.PerCell / (float)Valentine.PerCell);
        SoundPlayer.Choco(order);
        if (!done) yield break;
        // 1 マス分たまった: ハートが、箱に入る 1 粒に変わる
        filled = true;
        pillIcon.sprite = chocos[cell - 1].sprite;
        pillUntil = Time.time + 2.4f;
        SoundPlayer.Star();
        fx.Burst(fx.FromUi(pillHeart), 18, 560f, 52f);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            pillHeart.localScale = Vector3.one * (1.5f * UiFx.Overshoot(t / 0.3f)); // 紙カップまで見えるように、大きめに
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);
        filled = false;
        pillHeart.localScale = Vector3.one;
        pillIcon.sprite = heart;
        Gauge(pillGauge, pillWidth, Valentine.Full ? 1f : shownPoints % Valentine.PerCell / (float)Valentine.PerCell);
    }
}
