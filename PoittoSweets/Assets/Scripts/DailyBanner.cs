using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>タイトルの「きょうの おやつ」の札。クリアするまでは、プレゼントの箱がときどき揺れる</summary>
public class DailyBanner : MonoBehaviour
{
    public RawImage icon;
    public TextMeshProUGUI label;
    public RectTransform gift;
    public GameObject check;

    private int day = -1;

    private void OnEnable() => Refresh();

    /// <summary>日付が変わっていたら、中身を取り替える</summary>
    public void Refresh()
    {
        if (day == DailyMenu.Today || MergeSystem.Instance == null) return;
        day = DailyMenu.Today;
        var orders = DailyMenu.Stage(day).orders;
        StageFlow.SetIcon(icon, MergeSystem.Instance.tiers[orders[^1].tier - 1]);
        label.text = DailyMenu.Name(day);
        bool done = DailyMenu.Cleared(day);
        gift.gameObject.SetActive(!done);
        check.SetActive(done);
    }

    private void Update()
    {
        Refresh();
        float t = Time.time % 2.6f;
        float shake = t < 0.7f ? Mathf.Sin(t * 40f) * Mathf.Sin(t / 0.7f * Mathf.PI) : 0f;
        gift.localRotation = Quaternion.Euler(0f, 0f, shake * 9f);
        gift.localScale = Vector3.one * (1f + Mathf.Abs(shake) * 0.06f);
    }
}
