using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>「自由に遊ぶ」を押すと出る、遊び方を選ぶ画面。エンドレスか、タイムアタックか</summary>
public class ModePicker : MonoBehaviour
{
    public const string Title = "自由に遊ぶ";

    public GameObject panel;
    public RectTransform card;
    public TextMeshProUGUI endlessBest, timedBest;
    [Tooltip("タイムアタックで取った、いちばんよいメダル")]
    public Image medal;
    public TimeAttack timed;

    private void Start() => panel.SetActive(false);

    public void Open()
    {
        endlessBest.text = Progress.Best > 0 ? $"{Words.Best} {Progress.Best:N0}" : "";
        timedBest.text = TimeAttack.Best > 0 ? $"{Words.Best} {TimeAttack.Best:N0}" : "";
        int medals = TimeAttack.Medals(TimeAttack.Best);
        medal.gameObject.SetActive(medals > 0);
        if (medals > 0) medal.sprite = timed.medalOn[medals - 1];
        panel.SetActive(true);
        StartCoroutine(StageFlow.PopIn(card));
    }

    public void Close() => panel.SetActive(false);
}
