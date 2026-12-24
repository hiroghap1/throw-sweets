using UnityEngine;

/// <summary>
/// お菓子の足元に落ちる丸い影。カウンター面に貼り付き、高く飛ぶほど薄く広がる。
/// </summary>
public class SweetShadow : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private const float Hover = 0.01f;

    private Renderer rend;
    private MaterialPropertyBlock mpb;

    private void LateUpdate() => Place();

    public void Place()
    {
        Transform body = transform.parent;
        if (body == null) return;
        if (rend == null) rend = GetComponent<Renderer>();
        mpb ??= new MaterialPropertyBlock();

        float r = body.lossyScale.x * 0.5f;
        Vector3 p = body.position;
        float height = Mathf.Max(0f, p.y - r - InputHandler.SurfaceY(p.z));
        float lift = Mathf.Clamp01(height / 2.5f);

        // 光は右奥から。影は少し左へずれる
        float x = p.x - r * 0.22f - height * 0.12f;
        float z = p.z + r * 0.22f; // 絵の底（手前の縁）に影の縁がそろう位置
        transform.position = new Vector3(x, InputHandler.SurfaceY(z) + Hover, z);
        transform.rotation = Quaternion.Euler(90f + InputHandler.SlopeDegrees, 0f, 0f);
        mpb.SetColor(BaseColor, new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.3f, lift)));
        rend.SetPropertyBlock(mpb);
    }

    /// <summary>非 Play のルック確認ショット用</summary>
    public static void RefreshAll()
    {
        foreach (var s in FindObjectsByType<SweetShadow>(FindObjectsSortMode.None)) s.Place();
    }
}
