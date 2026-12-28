using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>お話の本だな。猫ごとに 3 話ずつ縦に並び、下に最後のお話。おねだりの画面から開く</summary>
public class StoryShelf : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public RectTransform root;
        public Image picture;
        [Tooltip("まだ開いていないときの、かぎと「あと n こ」")]
        public GameObject locked;
        public TextMeshProUGUI need;
        public GameObject fresh;
        [Tooltip("3 びきのお話だけ: 並べ方を変えるときに動かすもの")]
        public RectTransform art, name, heading;
    }

    public GameObject panel;
    public RectTransform card;
    public Card[] cards;
    public CatView[] cats;
    public TextMeshProUGUI note;
    public StoryBook book;
    [Tooltip("おねだりの画面のボタンの「NEW」")]
    public GameObject mark;
    public PartnerPicker picker;

    private const int Last = Stories.Final;

    private void Awake()
    {
        panel.SetActive(false);
        ShowMark();
    }

    private void ShowMark()
    {
        mark.SetActive(Stories.News);
        picker.ShowFresh();
    }

    public void Open()
    {
        for (int i = 0; i < cards.Length; i++) Show(i);
        Arrange();
        note.text = Stories.Pick;
        for (int i = 0; i < cats.Length; i++) cats[i].Set(i, CatView.Mood.Happy);
        picker.card.gameObject.SetActive(false); // 後ろのカードが透けて見えないように
        panel.SetActive(true);
        foreach (CatView c in cats) c.Hop();
        SoundPlayer.Meow();
        StartCoroutine(StageFlow.PopIn(card));
        if (Stories.IsNew(Last)) StartCoroutine(Reveal());
    }

    /// <summary>下の段の幅と、2 つ並べるときの間</summary>
    public const float Wide = 706f, Gap = 14f;

    // 下の段は、ふだんは最後のお話だけ。チョコの箱のお話もあるときは、半分ずつにする
    private void Arrange()
    {
        bool two = Stories.IsVisible(Stories.Secret);
        cards[Stories.Secret].root.gameObject.SetActive(two);
        foreach (int i in new[] { Stories.Final, Stories.Secret })
        {
            Card c = cards[i];
            float width = two ? (Wide - Gap) * 0.5f : Wide, side = i == Stories.Final ? -1f : 1f;
            c.root.sizeDelta = new Vector2(width, c.root.sizeDelta.y);
            c.root.anchoredPosition = new Vector2(two ? side * (width + Gap) * 0.5f : 0f, c.root.anchoredPosition.y);
            c.art.sizeDelta = new Vector2(width + 48f, c.art.sizeDelta.y);
            var picture = c.picture.rectTransform;
            var locked = (RectTransform)c.locked.transform;
            picture.anchoredPosition = locked.anchoredPosition = two ? new Vector2(0f, 26f) : new Vector2(-222f, 0f);
            picture.sizeDelta = two ? new Vector2(166f, 117f) : new Vector2(227f, 160f);
            c.name.anchoredPosition = two ? new Vector2(0f, -60f) : new Vector2(118f, 26f);
            c.name.sizeDelta = new Vector2(two ? width - 40f : 420f, 64f);
            c.heading.gameObject.SetActive(!two);
            ((RectTransform)c.fresh.transform).anchoredPosition = new Vector2(width * 0.5f - 47f, 86f);
        }
    }

    public void Close()
    {
        panel.SetActive(false);
        picker.card.gameObject.SetActive(true);
    }

    private void Show(int i)
    {
        Card c = cards[i];
        bool open = Stories.IsOpen(i);
        c.root.localScale = Vector3.one;
        c.root.localRotation = Quaternion.identity;
        c.locked.SetActive(!open);
        if (c.need != null) c.need.text = $"{Stories.Left}{Mathf.Max(1, Stories.ToOpen(i))}個";
        c.picture.color = open ? Color.white : new Color(0.58f, 0.50f, 0.54f);
        c.fresh.SetActive(Stories.IsNew(i));
    }

    /// <summary>読み終わって戻ってきた</summary>
    public void Refresh(int index)
    {
        bool closed = cards[Last].locked.activeSelf;
        for (int i = 0; i < cards.Length; i++) Show(i);
        ShowMark();
        note.text = Stories.Pick;
        if (closed && Stories.IsOpen(Last)) StartCoroutine(Reveal());
        else StartCoroutine(StageFlow.PopIn(cards[index].root));
    }

    // 最後のお話が開いたところを見せる
    private IEnumerator Reveal()
    {
        var fx = UiFx.Instance;
        note.text = Stories.Last.Replace("\n", " ");
        yield return new WaitForSeconds(0.4f);
        SoundPlayer.OpenBox();
        SoundPlayer.Star();
        fx.Burst(fx.FromUi(cards[Last].root), 26, 820f, 60f);
        foreach (CatView c in cats) c.Hop();
        StartCoroutine(fx.Confetti(1.8f));
        yield return StageFlow.PopIn(cards[Last].root);
    }

    public void Choose(int index)
    {
        if (Stories.IsOpen(index))
        {
            UiSound.Play(UiSound.Kind.Go);
            book.Read(index);
            return;
        }
        UiSound.Play(UiSound.Kind.Nope);
        note.text = index == Last ? Stories.Locked : index == Stories.Secret ? Stories.FromBox : string.Format(Stories.More, Stories.ToOpen(index));
        StartCoroutine(StageFlow.Shake(cards[index].root));
    }
}
