using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ステージ・日替わり・おねだりで失敗したときの「もうちょっと！」。1 回の挑戦につき 1 度、おたすけハートを 1 つ使って続きを遊べる。
/// ハートは 1 日 PerDay こで、どの遊びでも共通（HelpHearts がタイトルなどで見せる）。
/// 投げる数がなくなったら、あと Extra 回。手前にあふれたら、猫が手前をかたづける（残りが少なければ Extra 回まで足す）。
/// おねだりで ごきげんが 0 になったら、ごきげんを 1 つもどす。得点を競うエンドレスには出さない。
/// その日の分を使い切ったあとは、広告（Ads）を最後まで見ると続けられる。見せられる広告がないときは、何も聞かずに終わる。
/// </summary>
public class Encore : MonoBehaviour
{
    public const int Extra = 5, PerDay = 3;
    public const string Almost = "もうちょっと！", AskThrows = "あと 5回 なげるにゃ？", AskTidy = "てまえを かたづけて\nつづけるにゃ？", AskHeart = "もういちど おねがいにゃ！\nつづけるにゃ？", UseOne = "ハートを 1こ つかうにゃ",
        Missing = "あと これだけ！", Served = "とどけた お菓子", Record = "しんきろく！", ToRecord = "あと {0}こで しんきろく！";
    public const string AdThrows = "広告を みると\nあと 5回 なげられるにゃ！", AdTidy = "広告を みると\nてまえを かたづけるにゃ！", AdHeart = "広告を みると\nおねだりが つづくにゃ！", AdButton = "広告を見て つづける", AdWait = "じゅんびちゅう…",
        AdMore = "さいごまで みると\nつづけられるにゃ！", AdNone = "ごめんにゃ…\nいまは 広告が ないにゃ", AdFree = "あした {0}こに もどるにゃ";
    public static string AllWords => Almost + AskThrows + AskTidy + AskHeart + UseOne + Missing + Served + Record + ToRecord + "こ" + AdThrows + AdTidy + AdHeart + AdButton + AdWait + AdMore + AdNone + AdFree;

    public StageFlow flow;
    public SweetSpawner spawner;
    public GameObject panel;
    public RectTransform card;
    public TextMeshProUGUI title, ask, left;
    public CatView cat;
    [Tooltip("無料で続けるボタンと、広告を見て続けるボタン（同じ場所に、どちらかを出す）")]
    public GameObject freeButton, adButton;
    public TextMeshProUGUI adLabel;
    [Tooltip("広告の準備中は、うすくする")]
    public CanvasGroup adFade;
    [Tooltip("まだ届けていない注文")]
    public StageFlow.Slot[] slots;
    [Tooltip("囲みの見出しと、おねだりで届けた数、その下のひとこと")]
    public TextMeshProUGUI boxTitle, served, note;
    [Tooltip("おたすけハート")]
    public Image[] hearts;
    public Sprite heartOn, heartOff;

    /// <summary>自動テストでは、調べるときだけ出す</summary>
    public static bool Announce;

    /// <summary>続けるかどうかを聞いてから、続きが始まるまで。この間は投げられず、失敗にもならない</summary>
    public bool Busy { get; private set; }

    /// <summary>きょう、あと何回使えるか</summary>
    public static int Left => Progress.Load("encore_day", -1) == DailyMenu.Today ? Mathf.Max(0, PerDay - Progress.Load("encore_used")) : PerDay;

    private bool used, over, going, byAd;

    private static bool Partner => StageFlow.Current == StageFlow.Partner;
    private static bool Usable => StageFlow.Stage != null || Partner;
    private static int Coat => Partner ? PartnerMode.Cat : StageFlow.Stage.cat;

    private void Awake() => panel.SetActive(false);

    private void Start()
    {
        if (Usable && Left == 0) Ads.Prepare();
    }

    /// <summary>失敗する直前に呼ぶ。true なら、続けるかどうかを聞くので、まだ終わらせない。overflow = 手前にあふれた</summary>
    public bool Offer(bool overflow)
    {
        if (used || !Usable || !(Announce || !Application.isBatchMode)) return false;
        byAd = Left == 0;
        if (byAd && !Ads.Ready) return false;
        used = Busy = true;
        over = overflow;
        StartCoroutine(Ask());
        return true;
    }

    private IEnumerator Ask()
    {
        flow.cat.Set(Coat, CatView.Mood.Sad);
        yield return new WaitForSeconds(0.6f); // 何が起きたか、見てから
        title.text = over ? Words.Overflow : Almost;
        ask.text = byAd ? over ? AdTidy : Partner ? AdHeart : AdThrows : over ? AskTidy : Partner ? AskHeart : AskThrows;
        left.text = byAd ? string.Format(AdFree, PerDay) : UseOne;
        HelpHearts.Show(hearts, Left, heartOn, heartOff);
        freeButton.SetActive(!byAd);
        adButton.SetActive(byAd);
        ShowAdButton(AdButton, true);
        boxTitle.text = Partner ? Served : Missing;
        served.gameObject.SetActive(Partner);
        note.gameObject.SetActive(Partner);
        if (Partner)
        {
            int n = PartnerMode.Instance.Served, best = PartnerMode.Instance.BestBefore;
            served.text = $"{n}こ";
            note.text = n > best ? Record : best - n < 5 ? string.Format(ToRecord, best - n + 1) : PartnerMode.Note(PartnerMode.Bond(PartnerMode.Cat));
        }
        var orders = Partner ? new (int tier, int count)[0] : flow.Missing().ToArray();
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
        cat.Set(Coat, CatView.Mood.Want);
        cat.Hop();
        SoundPlayer.Meow();
        yield return StageFlow.PopIn(card);
    }

    public void Accept()
    {
        if (!panel.activeSelf || byAd || going) return;
        int n = PerDay - Left + 1;
        Progress.Save("encore_day", DailyMenu.Today);
        Progress.Save("encore_used", n);
        if (Left == 0) Ads.Prepare(); // 次の挑戦のために
        StopAllCoroutines();
        card.localScale = Vector3.one; // 出てくる途中で押したとき
        StartCoroutine(Spend(hearts[Left]));
    }

    // ハートが 1 つ、はじけて消えてから続きへ
    private IEnumerator Spend(Image heart)
    {
        going = true;
        heart.sprite = heartOff;
        SoundPlayer.Star();
        UiFx.Instance.Burst(UiFx.Instance.FromUi(heart.rectTransform), 12, 460f, 48f);
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            heart.transform.localScale = Vector3.one * (1f + 0.5f * Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI));
            yield return null;
        }
        heart.transform.localScale = Vector3.one;
        yield return Continue();
    }

    /// <summary>「広告を見て つづける」</summary>
    public void Watch()
    {
        if (!panel.activeSelf || !byAd || going || !Ads.Ready) return;
        StopAllCoroutines();
        card.localScale = Vector3.one; // 出てくる途中で押したとき
        StartCoroutine(WatchAd());
    }

    private IEnumerator WatchAd()
    {
        going = true;
        ShowAdButton(AdWait, false);
        var outcome = Ads.Outcome.Failed;
        yield return Ads.Show(o => outcome = o);
        if (outcome != Ads.Outcome.Closed)
        {
            // 出せなかったのは遊んでいる人のせいではないので、見たのと同じに続ける
            Ads.Prepare();
            yield return Continue();
            yield break;
        }

        // 途中で閉じた: わけを伝えて、次の広告が届いたら、もう一度えらべる
        going = false;
        ask.text = AdMore;
        cat.Hop();
        Ads.Prepare();
        while (Ads.Loading) yield return null;
        if (Ads.Ready) ShowAdButton(AdButton, true);
        else
        {
            ask.text = AdNone;
            adButton.SetActive(false);
        }
    }

    private void ShowAdButton(string label, bool on)
    {
        adLabel.text = label;
        adFade.alpha = on ? 1f : 0.7f;
        adFade.interactable = on;
    }

    private IEnumerator Continue()
    {
        going = true;
        Hide();
        flow.cat.Set(Coat, CatView.Mood.Happy);
        flow.cat.Hop();
        SoundPlayer.Meow();
        if (over) yield return flow.items.Tidy(GameManager.Instance.lineZ + 1f);
        if (Partner) yield return PartnerMode.Instance.Revive(over);
        else yield return flow.AddThrows(over ? Extra - flow.ThrowsLeft : Extra);
        going = Busy = false;
        if (GameManager.Instance.IsGameOver) yield break;
        if (flow.cat.mood == CatView.Mood.Happy) flow.cat.mood = CatView.Mood.Wait;
        spawner.Begin();
    }

    /// <summary>「おわる」と ×。いつもの結果の画面へ</summary>
    public void Decline()
    {
        if (!panel.activeSelf || going) return;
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
