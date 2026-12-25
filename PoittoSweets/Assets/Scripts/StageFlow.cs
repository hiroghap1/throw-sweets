using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ステージ選択 → 注文をこなす → 結果 の流れ。選んだステージは static で持ち、シーンを読み直して始める。
/// </summary>
[DefaultExecutionOrder(-50)]
public class StageFlow : MonoBehaviour
{
    public const int Select = -1, Endless = 0;

    /// <summary>1〜 = ステージ番号、0 = エンドレス、-1 = 選択画面</summary>
    public static int Current = Select;
    public static StageFlow Instance { get; private set; }
    public static Stages.Stage Stage => Current > 0 ? Stages.All[Current - 1] : null;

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
        public Image[] stars;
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

    [Tooltip("いまクリアすればもらえる星")]
    public Image[] liveStars;

    [Header("ステージの説明")]
    public GameObject introPanel;
    public RectTransform introCard;
    public TextMeshProUGUI introTitle;
    public Slot[] introSlots;
    [Tooltip("星 3 / 2 / 1 の条件")]
    public TextMeshProUGUI[] introRules;

    [Header("ステージ選択")]
    public GameObject selectPanel;
    public Tile[] tiles;
    public TextMeshProUGUI bestText;

    [Header("結果")]
    public GameObject resultPanel;
    public TextMeshProUGUI resultTitle;
    public TextMeshProUGUI resultInfo;
    public Image[] resultStars;
    public GameObject nextButton;
    public RectTransform resultRays;
    public RectTransform resultCard;
    public Sprite starOn, starOff;

    /// <summary>あと何回投げられるか（いま持っている分を含む）</summary>
    public int ThrowsLeft { get; private set; } = int.MaxValue;
    public int Used { get; private set; }
    public bool CanSpawn => Current != Select && ThrowsLeft > 0 && !introPanel.activeSelf;

    private int[] left;  // まだ作っていない数
    private int[] shown; // カードに出ている数（届いてから減らす）
    private float lastAction;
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
        bool stage = Stage != null;
        foreach (var go in playOnly) go.SetActive(Current != Select);
        GameManager.Instance.scoreText.gameObject.SetActive(Current == Endless);
        orderCard.SetActive(stage);
        throwsCard.SetActive(stage);
        resultPanel.SetActive(false);
        selectPanel.SetActive(Current == Select);
        introPanel.SetActive(stage && showIntro);
        showIntro = false;
        if (Current == Select)
        {
            for (int i = 0; i < tiles.Length; i++) SetStars(tiles[i].stars, Progress.Stars(i + 1));
            bestText.text = Progress.Best > 0 ? $"BEST {Progress.Best:N0}" : "";
        }
        if (!stage) return;

        orderTitle.text = $"STAGE {Current}";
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
        introTitle.text = $"STAGE {Current}";
        for (int i = 0; i < introSlots.Length; i++)
        {
            introSlots[i].root.gameObject.SetActive(i < left.Length);
            if (i >= left.Length) continue;
            introSlots[i].root.anchoredPosition += Vector2.right * ((i - (left.Length - 1) * 0.5f) * 300f);
            SetIcon(introSlots[i].icon, MergeSystem.Instance.tiers[Stage.orders[i].tier - 1]);
            introSlots[i].count.text = $"×{left[i]}";
        }
        int[] limits = { Stage.star3, Stage.star2, Stage.throws };
        for (int i = 0; i < 3; i++) introRules[i].text = $"{limits[i]}投以内";
        StartCoroutine(PopIn(introCard));
    }

    // カードが弾みながら出てくる
    private static IEnumerator PopIn(RectTransform card)
    {
        for (float t = 0f; t < 0.32f; t += Time.deltaTime)
        {
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, UiFx.Overshoot(t / 0.32f));
            yield return null;
        }
        card.localScale = Vector3.one;
    }

    private void Update()
    {
        // 投げ終わったら、転がって合わさるのを待ってから締める
        if (Stage == null || ThrowsLeft > 0 || GameManager.Instance.IsGameOver) return;
        if (Time.time - lastAction > 3.5f) GameManager.Instance.End(false, "NO MORE THROWS");
    }

    public void OnThrown()
    {
        Used++;
        lastAction = Time.time;
        if (Stage == null) return;
        ThrowsLeft--;
        ShowThrows();
    }

    /// <summary>合成でできたお菓子が注文の品なら、カウンターに置かずに届ける</summary>
    public bool TryDeliver(SweetData made, Vector3 position)
    {
        lastAction = Time.time;
        if (Stage == null || GameManager.Instance.IsGameOver) return false;
        int i = Array.FindIndex(Stage.orders, o => o.tier == made.tier);
        if (i < 0 || left[i] == 0) return false;
        left[i]--;
        StartCoroutine(Fly(made, position, i));
        if (left.All(n => n == 0)) GameManager.Instance.End(true, "CLEAR!");
        return true;
    }

    // できた場所でふくらみ、少し見せてから注文カードへ飛んでいく
    private IEnumerator Fly(SweetData made, Vector3 position, int slot)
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
        float end = slots[slot].icon.rectTransform.rect.width;
        for (float t = 0f; t < 0.55f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.55f);
            Vector2 to = flyLayer.InverseTransformPoint(slots[slot].icon.rectTransform.position);
            Place(Vector2.Lerp(From(), to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 90f), Mathf.Lerp(Size(), end, k));
            yield return null;
        }
        Destroy(icon.gameObject);
        Destroy(halo.gameObject);
        fx.Burst(fx.FromUi(slots[slot].icon.rectTransform), 18, 620f, 62f);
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
    public void ShowResult(bool cleared, string title, int score) => StartCoroutine(Result(cleared, title, score));

    private IEnumerator Result(bool cleared, string title, int score)
    {
        int stars = 0;
        if (cleared)
        {
            stars = Stage.Stars(Used);
            Progress.SaveStars(Current, stars);
        }
        int best = Progress.Best;
        if (Current == Endless) Progress.SaveBest(score);

        yield return new WaitForSeconds(cleared ? 1.6f : 0.8f); // 届くところ、または越えたところを見せてから
        resultPanel.SetActive(true);
        resultTitle.text = title;
        nextButton.SetActive(cleared && Current < Stages.All.Length);
        resultInfo.rectTransform.anchoredPosition = new Vector2(0f, nextButton.activeSelf ? 178f : 60f);
        foreach (var s in resultStars) s.gameObject.SetActive(Stage != null);
        SetStars(resultStars, 0);
        resultInfo.text = Current == Endless
            ? $"SCORE {score:N0}\n{(score > best ? "NEW RECORD!" : $"BEST {best:N0}")}"
            : cleared ? $"{Used}投でクリア！\n{Advice(stars)}" : "もう一度チャレンジ！";
        resultRays.gameObject.SetActive(cleared);
        StartCoroutine(PopIn(resultCard));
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
    }

    // 次の星まで、あと何投へらせばよいか
    private string Advice(int stars) =>
        stars >= 3 ? "パーフェクト！" : $"あと{Used - (stars == 2 ? Stage.star3 : Stage.star2)}投へらすと 星{stars + 1}つ";

    private IEnumerator SpinRays()
    {
        while (true)
        {
            resultRays.Rotate(0f, 0f, -22f * Time.deltaTime);
            yield return null;
        }
    }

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
        FindFirstObjectByType<SweetSpawner>().Begin();
    }

    public void Retry() => Go(Current);
    public void ToSelect() => Go(Select);

    private static void Go(int stage)
    {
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

    private void ShowThrows()
    {
        throwsText.text = ThrowsLeft.ToString();
        throwsText.color = ThrowsLeft <= 3 ? new Color(0.90f, 0.27f, 0.30f) : new Color(0.29f, 0.16f, 0.09f);
        // 次の 1 投でクリアしたときにもらえる星。条件を過ぎたら 1 つずつ消える
        int stars = Stage.Stars(Used + 1);
        if (stars >= liveCount) return;
        liveCount = stars;
        SetStars(liveStars, stars);
        StartCoroutine(PopIn(liveStars[stars].rectTransform));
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
