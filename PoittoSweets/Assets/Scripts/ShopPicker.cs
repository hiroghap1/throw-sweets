using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>お店を選ぶ画面。開いているお店を押すと、すぐそのお店へ移る。新しいお店が開いたときは、かぎが外れるところから見せる</summary>
public class ShopPicker : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public RectTransform root;
        public Image art, picture;
        [Tooltip("まだ開いていないときの、かぎと「あと ★n」（チョコの箱で開くお店は、そのことば）")]
        public RectTransform locked;
        public TextMeshProUGUI need;
        [Tooltip("「いま ここ」/「いく」")]
        public GameObject tagRoot;
        public Image tag;
        public TextMeshProUGUI tagText;
    }

    public GameObject panel;
    public RectTransform card;
    public Card[] cards;
    public CatView cat;
    public TextMeshProUGUI note, total;
    public Sprite tileHere, tileOther, tagHere, tagGo;
    [Tooltip("タイトルのボタンの札。新しいお店が開いたら NEW、もうすぐなら「あと n」")]
    public GameObject mark;
    public TextMeshProUGUI markText;

    private const int Near = 5; // 残りの星がこの数になったら、札で知らせる

    [Tooltip("お店が 6 つのときと、チョコの箱のお店も並ぶときの、1 段めの高さと段の間隔")]
    public Vector2 wide = new(434f, 300f), tight = new(446f, 281f);

    private bool leaving;

    private void Awake()
    {
        panel.SetActive(false);
        ShowMark();
    }

    private void ShowMark()
    {
        bool fresh = Shops.AnyNew, near = Shops.ToNext is > 0 and <= Near;
        mark.SetActive(fresh || near);
        markText.text = fresh ? "NEW" : $"{Shops.Left}{Shops.ToNext}";
    }

    public void Open()
    {
        int[] news = Enumerable.Range(0, cards.Length).Where(Shops.IsNew).ToArray();
        bool special = Enumerable.Range(0, cards.Length).Any(i => Shops.All[i].box && Shops.IsVisible(i));
        leaving = false;
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].root.gameObject.SetActive(Shops.IsVisible(i));
            if (!Shops.All[i].box) // 特別なお店が並ぶ間は、段をつめる
                cards[i].root.anchoredPosition = new Vector2(cards[i].root.anchoredPosition.x, (special ? tight.x : wide.x) - i / 2 * (special ? tight.y : wide.y));
            Show(i, Shops.IsOpen(i) && !news.Contains(i));
            cards[i].root.localScale = Vector3.one;
            cards[i].root.localRotation = Quaternion.identity;
        }
        total.text = Progress.TotalStars.ToString();
        note.text = Shops.Pick;
        cat.Set(Shops.Newest % Stages.CatNames.Length, CatView.Mood.Happy);
        panel.SetActive(true);
        cat.Hop();
        SoundPlayer.Meow();
        StartCoroutine(StageFlow.PopIn(card));
        note.rectTransform.anchoredPosition = new Vector2(0f, special ? -478f : -410f);
        ((RectTransform)total.transform.parent).anchoredPosition = new Vector2(0f, special ? -562f : -514f);
        total.transform.parent.localScale = Vector3.one * (special ? 0.8f : 1f);
        if (news.Length == 0) return;
        Shops.SetSeen(); // 途中で閉じられてもよいように、先に記録する
        ShowMark();
        StartCoroutine(Unlock(news));
    }

    public void Close()
    {
        if (leaving) return;
        StopAllCoroutines();
        panel.SetActive(false);
    }

    private void Show(int i, bool open)
    {
        Card c = cards[i];
        bool here = i == Shops.Current;
        c.locked.gameObject.SetActive(!open);
        c.locked.localScale = Vector3.one;
        if (c.need != null) c.need.text = Mathf.Max(0, Shops.All[i].stars - Progress.TotalStars).ToString();
        c.picture.color = open ? Color.white : new Color(0.62f, 0.55f, 0.58f);
        c.tagRoot.SetActive(open);
        c.tag.sprite = here ? tagHere : tagGo;
        c.tagText.text = here ? Shops.Here : Shops.Go;
        c.art.sprite = here ? tileHere : tileOther;
    }

    // かぎがゆれて外れ、絵が明るくなる
    private IEnumerator Unlock(int[] news)
    {
        var fx = UiFx.Instance;
        yield return new WaitForSeconds(0.7f);
        foreach (int i in news)
        {
            Card c = cards[i];
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                c.locked.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 52f) * 9f * t / 0.5f);
                yield return null;
            }
            c.locked.localRotation = Quaternion.identity;
            Show(i, true);
            SoundPlayer.OpenBox();
            SoundPlayer.Star();
            fx.Burst(fx.FromUi(c.picture.rectTransform), 24, 760f, 60f);
            note.text = Shops.All[i].name + Shops.Opened;
            cat.Hop();
            yield return StageFlow.PopIn(c.root);
            c.root.localScale = Vector3.one;
            yield return new WaitForSeconds(0.45f);
        }
        SoundPlayer.Meow();
        StartCoroutine(fx.Confetti(2.4f));
        for (int s = 1; s < SweetSets.All.Length; s++) // お店といっしょに開く、お菓子のセット
        {
            if (!news.Contains(SweetSets.All[s].shop)) continue;
            yield return new WaitForSeconds(1.6f);
            note.text = string.Format(SweetSets.Opened, SweetSets.All[s].name);
            cat.Hop();
            SoundPlayer.Star();
        }
    }

    /// <summary>お店のカードを押した</summary>
    public void Choose(int index)
    {
        if (leaving) return;
        Card c = cards[index];
        if (!Shops.IsOpen(index))
        {
            UiSound.Play(UiSound.Kind.Nope);
            note.text = Shops.All[index].box ? Valentine.ShopMore : string.Format(Shops.More, Shops.All[index].stars - Progress.TotalStars);
            StartCoroutine(StageFlow.Shake(c.root));
            return;
        }
        if (index == Shops.Current)
        {
            UiSound.Play(UiSound.Kind.Tap);
            note.text = Shops.All[index].note;
            cat.Hop();
            return;
        }
        UiSound.Play(UiSound.Kind.Go);
        StopAllCoroutines();
        Shops.Current = index;
        for (int i = 0; i < cards.Length; i++)
        {
            Show(i, Shops.IsOpen(i));
            cards[i].root.localScale = Vector3.one;
            cards[i].root.localRotation = Quaternion.identity;
        }
        note.text = Shops.All[index].note;
        cat.Hop();
        SoundPlayer.Meow();
        StartCoroutine(Leave(index));
    }

    // 少し見せてから閉じ、店内が変わるところを見せる
    private IEnumerator Leave(int index)
    {
        leaving = true;
        var fx = UiFx.Instance;
        fx.Burst(fx.FromUi(cards[index].picture.rectTransform), 16, 620f, 56f);
        yield return new WaitForSeconds(0.55f);
        ShopTime.Instance.Change();
        for (float t = 0f; t < 0.18f; t += Time.deltaTime)
        {
            card.localScale = Vector3.one * (1f - t / 0.18f);
            yield return null;
        }
        card.localScale = Vector3.one;
        leaving = false;
        panel.SetActive(false);
        StartCoroutine(fx.Confetti(1.4f));
        fx.Burst(Vector2.up * 260f, 26, 980f, 64f);
    }
}
