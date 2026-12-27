using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>相方の猫を選ぶ画面。好きなお菓子と得意わざ、どれだけ仲良しかを見せる。猫を押すと、すぐ始まる</summary>
public class PartnerPicker : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public CatView cat;
        public Image[] hearts;
        public TextMeshProUGUI note;
    }

    public GameObject panel;
    public RectTransform card;
    public Row[] rows;
    public TextMeshProUGUI bestText;
    public Sprite heartOn, heartOff;
    [Tooltip("タイトルのボタンの「NEW」。いちど開くまでと、まだ読んでいないお話があるときに出す")]
    public GameObject fresh;

    private void Awake()
    {
        panel.SetActive(false);
        ShowFresh();
    }

    public void ShowFresh() => fresh.SetActive(Progress.Load("partner_seen") == 0 || Stories.News);

    public void Open()
    {
        Progress.Save("partner_seen", 1);
        ShowFresh();
        for (int i = 0; i < rows.Length; i++)
        {
            int bond = PartnerMode.Bond(i), level = PartnerMode.Level(bond);
            for (int h = 0; h < rows[i].hearts.Length; h++) rows[i].hearts[h].sprite = h < level ? heartOn : heartOff;
            rows[i].note.text = PartnerMode.Note(bond);
            rows[i].cat.mood = CatView.Mood.Wait;
        }
        bestText.text = PartnerMode.Best > 0 ? PartnerMode.BestText(PartnerMode.Best) : "";
        panel.SetActive(true);
        foreach (var r in rows) r.cat.Hop();
        SoundPlayer.Meow();
        StartCoroutine(StageFlow.PopIn(card));
    }

    public void Close() => panel.SetActive(false);

    public void Pick(int coat) => StageFlow.Instance.PlayPartner(coat);
}
