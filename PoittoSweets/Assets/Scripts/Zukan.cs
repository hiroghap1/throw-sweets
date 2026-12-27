using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// おかしずかん。お菓子を育つ順に並べ、まだ出会っていないものは影で見せる。
/// 出会った記録は端末に残る（0 = まだ、1 = 出会ったが、ずかんでは見ていない、2 = 見た）。
/// </summary>
[DefaultExecutionOrder(-10)] // SafeAreaTop が元の位置を覚えるより先
public class Zukan : MonoBehaviour
{
    // ことば。シーンの組み立てのときに日本語フォントへ自動で入る
    public const string Title = "おかしずかん", Short = "ずかん", Unknown = "？？？", Found = "みつけた お菓子", Complete = "ぜんぶ みつけたにゃ！", New = "あたらしい お菓子！";

    [Serializable]
    public class Cell
    {
        public RectTransform root;
        public RawImage icon;
        public TextMeshProUGUI label;
        [Tooltip("はじめて見るお菓子の「NEW」")]
        public GameObject fresh;
    }

    public GameObject panel;
    public RectTransform card;
    [Tooltip("ティア 1〜11、最後がにじいろマカロン")]
    public Cell[] cells;
    public TextMeshProUGUI count;
    public Material silhouette;
    [Tooltip("ずかんを開くボタンの「NEW」")]
    public GameObject[] marks;

    [Header("遊んでいる途中のお知らせ")]
    public RectTransform toast;
    public CanvasGroup toastGroup;
    public RawImage toastIcon;
    public TextMeshProUGUI toastName;
    public Tutorial tutorial;

    private static Zukan instance;
    private static readonly Color Shade = new(0.88f, 0.66f, 0.64f);
    private Coroutine telling;

    private static string Key(int tier) => $"zukan_{tier}";
    private static int State(int tier) => Progress.Load(Key(tier));
    private int TierOf(int cell) => cell < cells.Length - 1 ? cell + 1 : 0;

    private void Awake()
    {
        instance = this;
        panel.SetActive(false);
        if (StageFlow.Current == StageFlow.Partner) toast.anchoredPosition += Vector2.down * 95f; // 猫の吹き出しの下
        toast.gameObject.SetActive(false);
        // ずかんができる前から遊んでいる人: クリアしたステージに出てきたお菓子は、もう出会っている（見なれたお菓子なので NEW は付けない）
        for (int s = 1; s <= Stages.All.Length; s++)
        {
            if (Progress.Stars(s) == 0) continue;
            Stages.Stage stage = Stages.All[s - 1];
            foreach (int tier in stage.bag.Concat(stage.orders.Select(o => o.tier)).Concat(stage.boxes.Select(b => b.tier))) Meet(tier, 2);
        }
        if (Progress.Load("gifts") > 0) Meet(0, 2); // 最初のプレゼントは、にじいろマカロン
        ShowMarks();
    }

    private static bool Meet(int tier, int state = 1)
    {
        if (State(tier) > 0) return false;
        Progress.Save(Key(tier), state);
        return true;
    }

    /// <summary>お菓子に出会った。tell = はじめてなら、画面でも知らせる（自分で作ったときだけ。手元に出ただけでは知らせない）</summary>
    public static void OnMet(SweetData data, bool tell)
    {
        if (!Meet(data.tier) || instance == null) return;
        instance.ShowMarks();
        if (!tell || instance.tutorial.Running) return;
        if (instance.telling != null) instance.StopCoroutine(instance.telling);
        instance.telling = instance.StartCoroutine(instance.Tell(data));
    }

    private void ShowMarks()
    {
        bool any = Enumerable.Range(0, cells.Length).Any(t => State(t) == 1);
        foreach (var m in marks) m.SetActive(any);
    }

    private IEnumerator Tell(SweetData data)
    {
        yield return new WaitForSeconds(0.7f); // 合体の星が散るのを待つ
        while (UiFx.Instance.praise.gameObject.activeSelf || tutorial.Talking) yield return null; // 「すごい！」や猫のひとことと重ならないように
        if (GameManager.Instance.IsGameOver) yield break;
        StageFlow.SetIcon(toastIcon, data);
        toastName.text = data.displayName;
        toast.gameObject.SetActive(true);
        const float sec = 2.1f;
        for (float t = 0f; t < sec && !GameManager.Instance.IsGameOver; t += Time.deltaTime)
        {
            toast.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, UiFx.Overshoot(t / 0.3f));
            toastGroup.alpha = Mathf.Min(Mathf.Clamp01(t / 0.12f), Mathf.Clamp01((sec - t) / 0.3f));
            toastIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(t * 9f) * Mathf.Exp(-t * 1.6f));
            yield return null;
        }
        toast.gameObject.SetActive(false);
    }

    public void Open()
    {
        var tiers = MergeSystem.Instance.tiers;
        SweetData rainbow = GetComponent<ItemBar>().rainbow;
        int known = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            int tier = TierOf(i), state = State(tier);
            SweetData data = tier == 0 ? rainbow : tiers[tier - 1];
            Cell c = cells[i];
            StageFlow.SetIcon(c.icon, data);
            c.icon.material = state > 0 ? null : silhouette;
            c.icon.color = state > 0 ? Color.white : Shade;
            c.label.text = state > 0 ? TwoLines(data.displayName) : Unknown;
            c.fresh.SetActive(state == 1);
            if (state > 0) known++;
            if (state == 1) Progress.Save(Key(tier), 2);
        }
        count.text = known == cells.Length ? Complete : $"{Found}  {known}/{cells.Length}";
        ShowMarks();
        panel.SetActive(true);
        StartCoroutine(StageFlow.PopIn(card));
    }

    // 長い名前は、ことばの切れ目で 2 行にする
    private static readonly string[] Tails = { "カップケーキ", "ロールケーキ", "いちごケーキ", "ケーキ", "マカロン" };

    private static string TwoLines(string name)
    {
        string tail = name.Length < 8 ? null : Array.Find(Tails, name.EndsWith);
        return tail == null ? name : $"{name[..^tail.Length]}\n{tail}";
    }

    public void Close() => panel.SetActive(false);
}
