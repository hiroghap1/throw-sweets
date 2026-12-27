using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// ステージと日替わりで失敗したときの「もうちょっと！」。1 回の挑戦につき 1 度、1 日 PerDay 回まで続きを遊べる。
/// 投げる数がなくなったら、あと Extra 回。手前にあふれたら、猫が手前をかたづける（残りが少なければ Extra 回まで足す）。
/// 得点を競うエンドレスとおねだりには出さない。
/// 広告を入れるときは、その日の分を使い切ったあと（Offer の Left == 0）に「広告を見て つづける」を出す。
/// </summary>
public class Encore : MonoBehaviour
{
    public const int Extra = 5, PerDay = 3;
    public const string Almost = "もうちょっと！", AskThrows = "あと 5回 なげるにゃ？", AskTidy = "てまえを かたづけて\nつづけるにゃ？", Left3 = "きょうは あと {0}回";
    public static string AllWords => Almost + AskThrows + AskTidy + Left3;

    public StageFlow flow;
    public SweetSpawner spawner;
    public GameObject panel;
    public RectTransform card;
    public TextMeshProUGUI title, ask, left;
    public CatView cat;
    [Tooltip("まだ届けていない注文")]
    public StageFlow.Slot[] slots;

    /// <summary>自動テストでは、調べるときだけ出す</summary>
    public static bool Announce;

    /// <summary>続けるかどうかを聞いてから、続きが始まるまで。この間は投げられず、失敗にもならない</summary>
    public bool Busy { get; private set; }

    /// <summary>きょう、あと何回使えるか</summary>
    public static int Left => Progress.Load("encore_day", -1) == DailyMenu.Today ? Mathf.Max(0, PerDay - Progress.Load("encore_used")) : PerDay;

    private bool used, over, going;

    private void Awake() => panel.SetActive(false);

    /// <summary>失敗する直前に呼ぶ。true なら、続けるかどうかを聞くので、まだ終わらせない。overflow = 手前にあふれた</summary>
    public bool Offer(bool overflow)
    {
        if (used || Left == 0 || StageFlow.Stage == null || !(Announce || !Application.isBatchMode)) return false;
        used = Busy = true;
        over = overflow;
        StartCoroutine(Ask());
        return true;
    }

    private IEnumerator Ask()
    {
        flow.cat.Set(StageFlow.Stage.cat, CatView.Mood.Sad);
        yield return new WaitForSeconds(0.6f); // 何が起きたか、見てから
        title.text = over ? Words.Overflow : Almost;
        ask.text = over ? AskTidy : AskThrows;
        left.text = string.Format(Left3, Left);
        var orders = flow.Missing().ToArray();
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].root.gameObject.SetActive(i < orders.Length);
            if (i >= orders.Length) continue;
            slots[i].root.anchoredPosition = new Vector2((i - (orders.Length - 1) * 0.5f) * 280f, slots[i].root.anchoredPosition.y);
            StageFlow.SetIcon(slots[i].icon, MergeSystem.Instance.tiers[orders[i].tier - 1]);
            slots[i].count.text = $"×{orders[i].count}";
        }
        flow.cat.gameObject.SetActive(false); // 同じ猫を 2 ひき見せない
        panel.SetActive(true);
        cat.Set(StageFlow.Stage.cat, CatView.Mood.Want);
        cat.Hop();
        SoundPlayer.Meow();
        yield return StageFlow.PopIn(card);
    }

    public void Accept()
    {
        if (!panel.activeSelf) return;
        int n = PerDay - Left + 1;
        Progress.Save("encore_day", DailyMenu.Today);
        Progress.Save("encore_used", n);
        StopAllCoroutines();
        StartCoroutine(Continue());
    }

    private IEnumerator Continue()
    {
        going = true;
        Hide();
        flow.cat.Set(StageFlow.Stage.cat, CatView.Mood.Happy);
        flow.cat.Hop();
        SoundPlayer.Meow();
        if (over) yield return flow.items.Tidy(GameManager.Instance.lineZ + 1f);
        yield return flow.AddThrows(over ? Extra - flow.ThrowsLeft : Extra);
        going = Busy = false;
        if (GameManager.Instance.IsGameOver) yield break;
        if (flow.cat.mood == CatView.Mood.Happy) flow.cat.mood = CatView.Mood.Wait;
        spawner.Begin();
    }

    /// <summary>「おわる」と ×。いつもの結果の画面へ</summary>
    public void Decline()
    {
        if (!panel.activeSelf) return;
        StopAllCoroutines();
        Hide();
        Busy = false;
        GameManager.Instance.End(false, over ? Words.Overflow : Words.OutOfThrows);
    }

    /// <summary>聞いている間に、転がったお菓子が合わさって注文がそろった</summary>
    public void Cancel()
    {
        if (!Busy || going) return;
        StopAllCoroutines();
        Hide();
        Busy = false;
    }

    private void Hide()
    {
        panel.SetActive(false);
        flow.cat.gameObject.SetActive(true);
    }
}
