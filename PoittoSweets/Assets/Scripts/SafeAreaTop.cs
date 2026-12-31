using UnityEngine;

/// <summary>画面上部の表示を、ノッチや Dynamic Island に隠れない位置まで下げる。</summary>
public class SafeAreaTop : MonoBehaviour
{
    public RectTransform[] targets;

    private float[] baseY;
    private float applied = -1f;

    private void Awake()
    {
        baseY = new float[targets.Length];
        for (int i = 0; i < targets.Length; i++) baseY[i] = targets[i].anchoredPosition.y;
    }

    /// <summary>表示の場所を変える。下げる分は、あとから足される</summary>
    public void Move(RectTransform target, Vector2 by)
    {
        target.anchoredPosition += by;
        baseY[System.Array.IndexOf(targets, target)] += by.y;
    }

    private void Update()
    {
        // もともと上端に余白があるので、その分は差し引く
        float inset = (Screen.height - Screen.safeArea.yMax) / GetComponent<Canvas>().scaleFactor;
        float shift = Mathf.Max(0f, inset - 20f);
        if (Mathf.Approximately(shift, applied)) return;
        applied = shift;
        for (int i = 0; i < targets.Length; i++)
        {
            Vector2 p = targets[i].anchoredPosition;
            p.y = baseY[i] - shift;
            targets[i].anchoredPosition = p;
        }
    }
}
