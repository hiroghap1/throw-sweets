using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>プレゼントまでの星のメーター（結果画面とステージ選択）</summary>
public class StarGauge : MonoBehaviour
{
    public Image[] stars;
    public RectTransform gift;
    public TextMeshProUGUI label;
    public Sprite on, off;

    public void Show(int count)
    {
        for (int i = 0; i < stars.Length; i++) stars[i].sprite = i < count ? on : off;
        int left = stars.Length - count;
        label.text = left > 0 ? $"あと{left}つで プレゼント！" : "プレゼントだにゃ！";
    }

    /// <summary>星が 1 つ飛んできて入る</summary>
    public IEnumerator Add(int count)
    {
        Show(count);
        RectTransform star = stars[Mathf.Clamp(count - 1, 0, stars.Length - 1)].rectTransform;
        SoundPlayer.Star();
        if (UiFx.Instance != null) UiFx.Instance.Burst(UiFx.Instance.FromUi(star), 8, 380f, 40f);
        for (float t = 0f; t < 0.22f; t += Time.deltaTime)
        {
            star.localScale = Vector3.one * (1f + 0.7f * Mathf.Sin(t / 0.22f * Mathf.PI));
            yield return null;
        }
        star.localScale = Vector3.one;
    }

    private void Update()
    {
        // もうすぐもらえるときは、箱がそわそわ揺れる
        bool near = stars[^2].sprite == on;
        gift.localRotation = Quaternion.Euler(0f, 0f, near ? Mathf.Sin(Time.time * 13f) * 7f * Mathf.Max(0f, Mathf.Sin(Time.time * 2.4f)) : 0f);
    }
}
