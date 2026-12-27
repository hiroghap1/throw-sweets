using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ログインスタンプ。遊びに来た日ごとに、猫が肉球のスタンプを 1 つ押してくれて、アイテムがもらえる。7 つでいっぱいになり、次の日から新しいカード。
/// 続けて来なくてもよい（休んだ日があっても、カードは消えない）。
/// </summary>
public class StampCard : MonoBehaviour
{
    [Serializable]
    public class Cell
    {
        public RectTransform root;
        public RectTransform stamp;
        [Tooltip("もらえるものの絵。押したあとは、うすくする")]
        public CanvasGroup content;

        public void Show(bool stamped)
        {
            stamp.gameObject.SetActive(stamped);
            content.alpha = stamped ? 0.28f : 1f;
        }
    }

    public const string Title = "スタンプカード", Short = "スタンプ", Welcome = "きてくれて ありがとにゃ！", Again = "また あした おすにゃ！",
        Got = " もらったにゃ！", All = "ぜんぶ もらえる！", GotAll = "3つとも もらったにゃ！";
    public static string AllWords => Title + Short + Welcome + Again + Got + All + GotAll;

    public const int Days = 7;
    /// <summary>1 〜 6 日めにもらえるもの。7 日めは全部</summary>
    public static readonly Items.Kind[] Rewards = { Items.Kind.Swap, Items.Kind.Paw, Items.Kind.Swap, Items.Kind.Rainbow, Items.Kind.Swap, Items.Kind.Paw };

    public GameObject panel;
    public RectTransform card;
    public Cell[] cells;
    public CatView cat;
    public TextMeshProUGUI note;
    [Tooltip("スタンプを押す、猫の手")]
    public RectTransform paw;
    public GameObject ok;
    public ItemBar items;

    /// <summary>これまでに押した数</summary>
    public static int Count => Progress.Load("stamps");
    /// <summary>きょうの分を、まだ押していない。自動テストでは、日付を決めたときだけ</summary>
    public static bool Due => Progress.Load("stamp_day", -1) != DailyMenu.Today && (DailyMenu.Forced >= 0 || !Application.isBatchMode);

    private void Awake() => panel.SetActive(false);

    /// <summary>カードを見る。きょうの分がまだなら、押すところから</summary>
    public void Open()
    {
        bool due = Due;
        int before = Count;
        int filled = due ? before % Days : before == 0 ? 0 : (before - 1) % Days + 1; // 7 つ押した日は、いっぱいのカードを見せる
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Show(i < filled);
            cells[i].stamp.localScale = Vector3.one;
            cells[i].root.localScale = Vector3.one;
        }
        paw.gameObject.SetActive(false);
        note.transform.localScale = ok.transform.localScale = Vector3.one;
        ok.SetActive(!due);
        note.text = due ? Welcome : Again;
        cat.Set((before + (due ? 0 : Days - 1)) % Stages.CatNames.Length, CatView.Mood.Happy);
        panel.SetActive(true);
        cat.Hop();
        SoundPlayer.Meow();
        StartCoroutine(StageFlow.PopIn(card));
        if (!due) return;

        // 途中で閉じられてもよいように、先に記録する
        Progress.Save("stamp_day", DailyMenu.Today);
        Progress.Save("stamps", before + 1);
        if (filled < Rewards.Length) Items.Give(Rewards[filled]);
        else foreach (Items.Kind kind in Enum.GetValues(typeof(Items.Kind))) Items.Give(kind);
        items.Refresh();
        StartCoroutine(Press(filled));
    }

    public void Close()
    {
        StopAllCoroutines();
        panel.SetActive(false);
    }

    private IEnumerator Press(int index)
    {
        Cell cell = cells[index];
        yield return new WaitForSeconds(0.75f);
        var fx = UiFx.Instance;
        var veil = (RectTransform)panel.transform;
        paw.gameObject.SetActive(true);
        Vector2 at = veil.InverseTransformPoint(cell.stamp.TransformPoint(cell.stamp.rect.center));
        Vector2 rest = new(at.x * 0.4f, -veil.rect.height * 0.5f - paw.rect.height * 0.2f), above = at + new Vector2(14f, 46f);
        for (float t = 0f; t < 0.42f; t += Time.deltaTime) // のびてきて、ねらいを定める
        {
            Pose(Vector2.Lerp(rest, above, Mathf.SmoothStep(0f, 1f, t / 0.42f)), 1.12f);
            yield return null;
        }
        for (float t = 0f; t < 0.22f; t += Time.deltaTime)
        {
            Pose(above + Vector2.up * (Mathf.Sin(t / 0.22f * Mathf.PI) * 16f), 1.12f);
            yield return null;
        }
        for (float t = 0f; t < 0.08f; t += Time.deltaTime)
        {
            Pose(Vector2.Lerp(above, at, t / 0.08f), Mathf.Lerp(1.12f, 0.92f, t / 0.08f));
            yield return null;
        }
        SoundPlayer.Stamp();
        for (float t = 0f; t < 0.16f; t += Time.deltaTime) // ぎゅっ
        {
            Pose(at, 0.92f);
            cell.root.localScale = Vector3.one * 0.93f;
            yield return null;
        }
        cell.Show(true);
        bool last = index == Rewards.Length;
        fx.Burst(fx.FromUi(cell.stamp), last ? 26 : 14, last ? 820f : 560f, 56f);
        note.text = last ? GotAll : Items.Info[(int)Rewards[index]].name + Got;
        cat.Hop();
        SoundPlayer.Star();
        SoundPlayer.Meow();
        if (last)
        {
            SoundPlayer.OpenBox();
            StartCoroutine(fx.Confetti(2.4f));
        }
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            Pose(Vector2.Lerp(at, rest, Mathf.SmoothStep(0f, 1f, t / 0.4f)), 1f);
            float k = Mathf.Exp(-t * 11f) * Mathf.Cos(t * 32f);
            cell.root.localScale = new Vector3(1f + 0.10f * k, 1f - 0.10f * k, 1f);
            cell.stamp.localScale = Vector3.one * (1f + 0.22f * Mathf.Exp(-t * 14f));
            note.transform.localScale = Vector3.one * UiFx.Overshoot(t / 0.3f);
            yield return null;
        }
        cell.root.localScale = cell.stamp.localScale = note.transform.localScale = Vector3.one;
        paw.gameObject.SetActive(false);
        ok.SetActive(true);
        yield return StageFlow.PopIn((RectTransform)ok.transform);

        void Pose(Vector2 p, float scale)
        {
            paw.localPosition = p;
            paw.localScale = Vector3.one * scale;
            paw.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-p.x * 0.03f, -14f, 14f));
        }
    }
}
