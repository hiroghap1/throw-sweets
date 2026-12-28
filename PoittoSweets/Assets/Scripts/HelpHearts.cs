using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「おたすけハート」の札。きょう、あと何回「もうちょっと！」（Encore）を無料で使えるかを、ハートの数で見せる。
/// タイトル・ステージ選択・相方選びに置く。押すと、使いみちを猫のことばで教える。0 こでも、遊ぶことはできる。
/// </summary>
public class HelpHearts : MonoBehaviour
{
    public const string Title = "おたすけ",
        About = "しっぱいしても\nハート 1こで つづけられるにゃ！\nあした 3こに もどるにゃ！",
        Empty = "ハートが なくても\n広告を みると つづけられるにゃ！\nあした 3こに もどるにゃ！";
    public static string AllWords => Title + About + Empty;

    public Image[] hearts;
    public Sprite on, off;
    public RectTransform bubble;
    public TextMeshProUGUI text;

    private int shown = -1;

    private void OnEnable()
    {
        bubble.gameObject.SetActive(false);
        Refresh();
    }

    private void Update()
    {
        if (shown != Encore.Left) Refresh(); // 開いたまま日付が変わったとき
    }

    private void Refresh()
    {
        shown = Encore.Left;
        Show(hearts, shown, on, off);
    }

    public static void Show(Image[] hearts, int count, Sprite on, Sprite off)
    {
        for (int i = 0; i < hearts.Length; i++) hearts[i].sprite = i < count ? on : off;
    }

    public void Explain()
    {
        StopAllCoroutines();
        bool open = !bubble.gameObject.activeSelf;
        bubble.gameObject.SetActive(open);
        if (open) StartCoroutine(Talk());
    }

    private IEnumerator Talk()
    {
        text.text = shown > 0 ? About : Empty;
        SoundPlayer.Meow();
        yield return StageFlow.PopIn(bubble);
        yield return new WaitForSeconds(4.5f);
        bubble.gameObject.SetActive(false);
    }
}
