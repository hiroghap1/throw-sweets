using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>「自由に遊ぶ」を押すと出る、遊び方を選ぶ画面。上でお菓子のセットを選び、下でエンドレスかタイムアタックを始める</summary>
public class ModePicker : MonoBehaviour
{
    public const string Title = "自由に遊ぶ";

    [Serializable]
    public class SetCard
    {
        public RectTransform root;
        public Image art, picture;
        [Tooltip("まだ開いていないときの、錠前と「あと ★n」")]
        public GameObject locked;
        public TextMeshProUGUI need;
        public GameObject check, fresh;
    }

    public GameObject panel;
    public RectTransform card;
    public TextMeshProUGUI endlessBest, timedBest, note;
    [Tooltip("タイムアタックで取った、いちばんよいメダル")]
    public Image medal;
    public TimeAttack timed;
    [Tooltip("お菓子のセット。SweetSets.All の順")]
    public SetCard[] sets;
    public Sprite tileHere, tileOther;
    [Tooltip("エンドレスの絵。選んだセットの、いちばん大きなお菓子になる")]
    public RawImage endlessIcon;
    [Tooltip("ステージ選択の「自由に遊ぶ」に付ける NEW")]
    public GameObject mark;

    private SweetData grand; // 基本セットの、いちばん大きなお菓子

    private void Start()
    {
        panel.SetActive(false);
        mark.SetActive(SweetSets.AnyNew);
    }

    public void Open()
    {
        endlessBest.text = Progress.Best > 0 ? $"{Words.Best} {Progress.Best:N0}" : "";
        timedBest.text = TimeAttack.Best > 0 ? $"{Words.Best} {TimeAttack.Best:N0}" : "";
        int medals = TimeAttack.Medals(TimeAttack.Best);
        medal.gameObject.SetActive(medals > 0);
        if (medals > 0) medal.sprite = timed.medalOn[medals - 1];
        note.text = SweetSets.Pick;
        for (int i = 0; i < sets.Length; i++)
        {
            bool fresh = SweetSets.IsNew(i);
            sets[i].fresh.SetActive(fresh);
            if (fresh) SweetSets.SetSeen(i);
        }
        mark.SetActive(false);
        ShowSets();
        panel.SetActive(true);
        StartCoroutine(StageFlow.PopIn(card));
    }

    private void ShowSets()
    {
        int now = SweetSets.Current;
        for (int i = 0; i < sets.Length; i++)
        {
            SetCard c = sets[i];
            bool open = SweetSets.IsOpen(i);
            c.art.sprite = i == now ? tileHere : tileOther;
            c.picture.color = open ? Color.white : new Color(0.62f, 0.55f, 0.58f);
            c.check.SetActive(i == now);
            c.locked.SetActive(!open);
            c.need.text = Mathf.Max(0, Shops.All[SweetSets.All[i].shop].stars - Progress.TotalStars).ToString();
        }
        if (grand == null) grand = MergeSystem.Instance.tiers[^1];
        StageFlow.SetIcon(endlessIcon, now == 0 ? grand : SweetSets.Load(now, grand.tier));
    }

    /// <summary>お菓子のセットを押した</summary>
    public void ChooseSet(int index)
    {
        SetCard c = sets[index];
        if (!SweetSets.IsOpen(index))
        {
            UiSound.Play(UiSound.Kind.Nope);
            note.text = string.Format(SweetSets.Locked, Shops.All[SweetSets.All[index].shop].name);
            StartCoroutine(StageFlow.Shake(c.root));
            return;
        }
        UiSound.Play(UiSound.Kind.Tap);
        note.text = SweetSets.All[index].note;
        c.fresh.SetActive(false);
        if (index == SweetSets.Current) return;
        SweetSets.Current = index;
        ShowSets();
        StartCoroutine(StageFlow.PopIn(c.check.transform as RectTransform));
        var fx = UiFx.Instance;
        fx.Burst(fx.FromUi(c.picture.rectTransform), 12, 520f, 50f);
    }

    public void Close() => panel.SetActive(false);
}
