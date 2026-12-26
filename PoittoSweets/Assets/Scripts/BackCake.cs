using UnityEngine;

/// <summary>
/// 奥のケーキ。背景の絵から切り抜いたものを、テーブルクロスの上に重ねてある（後ろの絵にも同じケーキが描かれているので、元の大きさより縮めない）。
/// お菓子が当たると、ぽよんと揺れる。当たり判定は奥の壁が受ける。
/// </summary>
public class BackCake : MonoBehaviour
{
    public static BackCake Instance { get; private set; }

    [Tooltip("ケーキの絵")]
    public Transform picture;
    [Tooltip("中央からこの幅（m）までに当たったら、ケーキに当たったとみなす")]
    public float halfWidth = 1.2f;

    /// <summary>当たった回数（自動テスト用）</summary>
    public static int HitCount;

    private Vector3 size, home;
    private float start = -9f, power;

    private void Awake()
    {
        Instance = this;
        size = picture.localScale;
        home = picture.localPosition;
    }

    /// <summary>お菓子が奥の壁に当たった。ケーキの所なら揺れて true</summary>
    public bool Hit(float x, float speed)
    {
        if (Mathf.Abs(x) > halfWidth || speed < 0.9f) return false;
        HitCount++;
        Wobble(Mathf.InverseLerp(0.5f, 5f, speed));
        return true;
    }

    /// <summary>strength = 0（かすか）〜 1</summary>
    public void Wobble(float strength)
    {
        float left = power * Mathf.Exp(-(Time.time - start) * 5f);
        if (strength < left) return; // 大きく揺れている途中の、小さな当たり
        (start, power) = (Time.time, strength);
    }

    private void LateUpdate()
    {
        float t = Time.time - start;
        float s = t < 1.2f ? Mathf.Sin(t * 19f) * Mathf.Exp(-t * 5f) * Mathf.Lerp(0.035f, 0.10f, power) : 0f;
        // 横へふくらむ → 縦へのびる、をくり返す。皿は動かさない
        var scale = new Vector3(size.x * (1f + Mathf.Max(0f, s)), size.y * (1f + Mathf.Max(0f, -s) * 1.2f), size.z);
        picture.localScale = scale;
        picture.localPosition = home + Vector3.up * ((scale.y - size.y) * 0.5f);
    }
}
