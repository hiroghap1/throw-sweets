using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面と「あそびかた」の説明。奥のケーキの下にロゴを置き、手前で猫たちにお菓子を投げて見せる。
/// 起動直後は、起動画面（LaunchColor の地の中央にロゴ）と同じ絵から始めて、つなぎ目なくタイトルへ移る。
/// </summary>
public class TitleView : MonoBehaviour
{
    public static readonly Color LaunchColor = new(1f, 0.87f, 0.86f);
    /// <summary>起動画面でのロゴの幅（画面の幅に対する割合）</summary>
    public const float LaunchLogoWidth = 0.82f;

    // あそびかたの文。シーンの組み立てのときに日本語フォントへ自動で入る
    public static readonly string[] HowTo =
    {
        "なぞってねらって\n離すとぽいっ！",
        "同じお菓子を\nくっつけて大きく！",
        "猫が欲しいものを\n作って届けよう！",
        "リボンの手前に\nたまるとおしまい！",
    };
    public const string HowToTitle = "遊びかた", TryLabel = "やってみる";

    public RectTransform panel;
    public RectTransform logo;
    [Tooltip("上に下がる日よけ")]
    public RectTransform awning;
    [Tooltip("猫の列。ロゴとボタンの間に置く")]
    public RectTransform cast;
    public CatView[] cats;
    public RectTransform buttons;
    [Tooltip("投げて見せるお菓子")]
    public RawImage sweet;
    [Tooltip("起動画面と同じ色のおおい")]
    public Image cover;

    [Tooltip("ステージのボタンと、パートナーモードのボタン。はじめて遊ぶ人には、ステージだけを見せる")]
    public RectTransform startButton, partnerButton;
    [Tooltip("はじめて遊ぶ人には、まん中に寄せる 2 つ")]
    public RectTransform howToButton, zukanButton;
    public DailyBanner daily;
    public GameObject stampButton;
    public PartnerPicker picker;
    public StampCard stamps;
    public ShopPicker shops;
    public ChocoBox choco;
    public GameObject shopButton;
    [Tooltip("お店ごとの日よけの色。ないお店は、はじめのまま")]
    public Image awningArt;
    public Sprite awningBase;
    public Zukan zukan;
    /// <summary>タイトルに戻ったら、相方を選ぶ画面を開く</summary>
    public static bool ChoosePartner;

    [Tooltip("おたすけハートの札。日よけの下、右の端")]
    public RectTransform help;

    [Tooltip("「このアプリについて」を開く i のボタン。日よけの下、左の端")]
    public RectTransform infoButton;
    public About about;

    public GameObject howToPanel;
    public RectTransform howToCard;
    [Tooltip("「やってみる」。遊んでいる途中に開いたときは出さない")]
    public GameObject tryButton;

    private static bool opened; // 起動してから 1 回だけ、起動画面からつなぐ
    private float open = 1f;    // 0 = 起動画面、1 = タイトル
    private float logoPop = -9f;

    /// <summary>ボタンの高さの合計（「今日のおやつ」の札を除く）</summary>
    public const float ButtonsHeight = 256f;

    private const float LogoAspect = 0.5346f; // Logo.png の高さ / 幅

    private void Start()
    {
        howToPanel.SetActive(false);
        bool title = StageFlow.Current == StageFlow.Title;
        panel.gameObject.SetActive(title);
        if (!title) return;
        GameManager.Instance.launchLine.enabled = false;
        if (Tutorial.FirstTime)
        {
            partnerButton.gameObject.SetActive(false);
            daily.gameObject.SetActive(false);
            stampButton.SetActive(false);
            shopButton.SetActive(false);
            help.gameObject.SetActive(false);
            startButton.anchoredPosition = new Vector2(0f, startButton.anchoredPosition.y);
            howToButton.anchoredPosition = new Vector2(-107f, howToButton.anchoredPosition.y);
            zukanButton.anchoredPosition = new Vector2(107f, zukanButton.anchoredPosition.y);
            buttons.sizeDelta = new Vector2(buttons.sizeDelta.x, ButtonsHeight);
        }
        if (ChoosePartner) picker.Open();
        ChoosePartner = false;
        sweet.gameObject.SetActive(false);
        ShowAwning();
        Place();
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        if (!opened)
        {
            opened = true;
            open = 0f;
            cover.color = LaunchColor;
            for (int i = 0; i < 3; i++) yield return null; // 読み込み直後の長い 1 コマで、動きが飛ばないように
            for (float t = 0f; t < 0.75f; t += Mathf.Min(Time.deltaTime, 0.04f))
            {
                open = Mathf.SmoothStep(0f, 1f, t / 0.75f);
                yield return null;
            }
            open = 1f;
        }
        cover.gameObject.SetActive(false);
        logoPop = Time.time;
        var fx = UiFx.Instance;
        fx.Burst(fx.FromUi(logo), 22, 900f, 62f);
        foreach (var c in cats) c.Hop();
        StartCoroutine(Twinkle());
        yield return new WaitForSeconds(0.8f);
        yield return Toss();
    }

    // ロゴのまわりで、ときどき光る
    private IEnumerator Twinkle()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(0.35f, 0.8f));
            if (Covered) continue;
            Vector2 half = logo.rect.size * 0.5f;
            UiFx.Instance.Trail(UiFx.Instance.FromUi(logo) + new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y)), 150f);
        }
    }

    // 何かのパネルを開いている
    private bool Covered => howToPanel.activeSelf || about.panel.activeSelf || picker.panel.activeSelf || stamps.panel.activeSelf || shops.panel.activeSelf || choco.panel.activeSelf || zukan.panel.activeSelf;

    // お菓子を 1 つずつ、猫の口へぽいっと投げる
    private IEnumerator Toss()
    {
        var fx = UiFx.Instance;
        var tiers = MergeSystem.Instance.tiers;
        int tier = -1, cat = -1;
        var rt = sweet.rectTransform;
        while (true)
        {
            if (StampCard.Due && !Tutorial.FirstTime && !Covered) stamps.Open(); // 開いたまま日付が変わったときも
            if (Shops.News && !Tutorial.FirstTime && !Covered) shops.Open();
            if (ChocoBox.Calling && !Covered) choco.Open();
            tier = Other(tier, tiers.Length - 1);
            cat = Other(cat, cats.Length);
            CatView eater = cats[cat];
            StageFlow.SetIcon(sweet, tiers[tier]);
            sweet.gameObject.SetActive(true);
            rt.localRotation = Quaternion.identity;
            eater.Show(CatView.Mood.Want, 1.9f);
            for (float t = 0f; t < 1.05f; t += Time.deltaTime)
            {
                rt.anchoredPosition = Hand;
                float dip = Mathf.Clamp01((t - 0.8f) / 0.25f); // 投げる前に、しゃがむ
                rt.localScale = Vector3.Scale(Vector3.one * UiFx.Overshoot(t / 0.3f), new Vector3(1f + 0.12f * dip, 1f - 0.16f * dip, 1f));
                yield return null;
            }
            float turn = Random.value < 0.5f ? -360f : 360f, nextTrail = 0f;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = t / 0.7f;
                Vector2 at = Vector2.Lerp(Hand, panel.InverseTransformPoint(eater.Mouth), k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 230f);
                rt.anchoredPosition = at;
                rt.localRotation = Quaternion.Euler(0f, 0f, turn * k);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.42f, k);
                if (t >= nextTrail)
                {
                    nextTrail = t + 0.06f;
                    fx.Trail(at, 110f);
                }
                yield return null;
            }
            sweet.gameObject.SetActive(false);
            eater.Show(CatView.Mood.Eat, 0.9f);
            eater.Hop();
            fx.Burst(panel.InverseTransformPoint(eater.Mouth), 10, 460f, 46f);
            yield return new WaitForSeconds(0.9f);
            eater.Show(CatView.Mood.Happy, 1.1f);
            yield return new WaitForSeconds(0.7f);
        }

        static int Other(int last, int count) => (last + Random.Range(1, count)) % count;
    }

    // お菓子を持っておく場所（ボタンのすぐ上）
    private Vector2 Hand => new(0f, buttons.anchoredPosition.y - panel.rect.height * 0.5f + buttons.rect.height + 78f);

    private void LateUpdate()
    {
        if (!panel.gameObject.activeSelf) return;
        Place();
        if (shownAwning != Shops.Current) ShowAwning();
    }

    private int shownAwning = -1;

    private void ShowAwning()
    {
        shownAwning = Shops.Current;
        Sprite own = shownAwning == 0 ? null : Shops.Load<Sprite>("Awning" + Shops.All[shownAwning].id);
        awningArt.sprite = own != null ? own : awningBase;
    }

    // 画面の縦横比によって奥のケーキの位置が変わるので、それに合わせて並べる
    private void Place()
    {
        Vector2 size = panel.rect.size;
        float inset = Screen.safeArea.yMin / GetComponent<Canvas>().scaleFactor;
        buttons.anchoredPosition = new Vector2(0f, 26f + Mathf.Max(0f, inset - 12f));

        Camera cam = Camera.main;
        Transform backdrop = cam.transform.Find("Backdrop");
        // 背景の絵の中での、奥のケーキの皿といちごの先（絵の中央からの高さの割合）
        float InPicture(float y) => UiFx.Instance.FromWorld(backdrop.TransformPoint(0f, y / CameraFit.BackdropMargin, 0f), cam).y;
        float plate = InPicture(0.192f), berry = InPicture(0.312f);
        // 日よけ: いちごにかからない所まで。ノッチの下にも、しましまが見えるように
        float notch = (Screen.height - Screen.safeArea.yMax) / GetComponent<Canvas>().scaleFactor;
        float hem = Mathf.Max((size.y * 0.5f - berry) * 0.52f, Mathf.Min(notch + 40f, size.y * 0.5f - berry - 20f));
        awning.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(awning.rect.height, awning.rect.height - 30f - hem, UiFx.Overshoot(open)));
        awning.localScale = new Vector3(Mathf.Max(1f, size.x / 1150f), 1f, 1f);
        help.anchoredPosition = new Vector2(Mathf.Min(size.x * 0.5f, 540f) - 22f - help.rect.width * 0.5f, awning.anchoredPosition.y - awning.rect.height + 30f - 44f - help.rect.height * 0.5f);
        help.localScale = Vector3.one * (picker.panel.activeSelf ? 0f : 1f); // 相方選びにも同じ札があるので、2 つ見せない
        infoButton.anchoredPosition = new Vector2(-Mathf.Min(size.x * 0.5f, 540f) + 26f + infoButton.rect.width * 0.5f, help.anchoredPosition.y);
        choco.button.anchoredPosition = infoButton.anchoredPosition + new Vector2(34f, -(infoButton.rect.height + choco.button.rect.height) * 0.5f - 22f);
        float bottom = Hand.y + 95f;
        float room = Mathf.Max(330f, plate + 34f - bottom - 260f); // タブレットなど縦が短い画面では、ロゴを縮めて猫の場所を残す
        float width = Mathf.Min(size.x * 0.95f, 960f, room / LogoAspect), height = width * LogoAspect;
        var home = new Vector2(0f, plate + 34f - height * 0.5f);
        width = Mathf.Lerp(size.x * LaunchLogoWidth, width, open);
        logo.anchoredPosition = Vector2.Lerp(Vector2.zero, home, open);
        logo.sizeDelta = new Vector2(width, width * LogoAspect);
        float pop = Time.time - logoPop;
        float jelly = Mathf.Sin(pop * 17f) * Mathf.Exp(-pop * 4.5f) * 0.075f + Mathf.Sin(Time.time * 1.9f) * 0.008f * open;
        logo.localScale = new Vector3(1f + jelly, 1f - jelly, 1f);
        if (cover.gameObject.activeSelf)
        {
            Color c = LaunchColor;
            c.a = 1f - Mathf.Clamp01(open * 1.6f);
            cover.color = c;
        }

        float top = home.y - height * 0.5f;
        float cat = Mathf.Min(top - bottom + 40f, 400f);
        cast.localScale = Vector3.one * (cat / 400f * Mathf.Min(1f, size.x / 1020f));
        cast.anchoredPosition = new Vector2(0f, Mathf.Lerp(bottom, top - cat, 0.45f));
    }

    // ---- ボタン ----
    /// <summary>はじめて遊ぶ人は、選択画面を通らずにステージ 1 へ</summary>
    public void Begin()
    {
        if (Tutorial.FirstTime) StageFlow.Instance.Play(1);
        else StageFlow.Instance.ToSelect();
    }

    public void OpenHowTo()
    {
        tryButton.SetActive(StageFlow.Current == StageFlow.Title);
        howToPanel.SetActive(true);
        StartCoroutine(StageFlow.PopIn(howToCard));
    }

    public void CloseHowTo() => howToPanel.SetActive(false);

    public void Try()
    {
        Tutorial.Requested = true;
        StageFlow.Instance.Play(1);
    }
}
