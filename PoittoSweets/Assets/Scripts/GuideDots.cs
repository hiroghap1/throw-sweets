using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 投げる向きを示す光の点線。点は常に画面を向く丸で、奥へ行くほど小さく見える。
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GuideDots : MonoBehaviour
{
    [Tooltip("点の絵（光のにじみ込み）の大きさ")]
    public float size = 0.21f;
    [Tooltip("点の間隔")]
    public float spacing = 0.33f;

    private const int Max = 40;
    private Mesh mesh;
    private readonly Vector3[] vertices = new Vector3[Max * 4];

    private void Init()
    {
        if (mesh != null) return;
        var uv = new Vector2[Max * 4];
        var tris = new int[Max * 6];
        for (int i = 0; i < Max; i++)
        {
            int v = i * 4, t = i * 6;
            uv[v] = new Vector2(0, 0); uv[v + 1] = new Vector2(0, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, 0);
            tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
            tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }
        mesh = new Mesh { name = "GuideDots", hideFlags = HideFlags.DontSave, vertices = vertices, uv = uv, triangles = tris };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    /// <summary>道なり（ワールド座標の折れ線）に点を並べる。両端は skipStart / skipEnd だけ空ける</summary>
    public void Show(IReadOnlyList<Vector3> path, float skipStart, float skipEnd, Camera cam)
    {
        Init();
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Vector3 fullRight = cam.transform.right * (size * 0.5f), fullUp = cam.transform.up * (size * 0.5f);
        float total = 0f;
        for (int i = 1; i < path.Count; i++) total += Vector3.Distance(path[i - 1], path[i]);

        int count = 0;
        float walked = 0f, next = skipStart;
        for (int i = 1; i < path.Count && count < Max; i++)
        {
            float step = Vector3.Distance(path[i - 1], path[i]);
            bool falling = path[i].y < path[i - 1].y - step * 0.12f; // 地面の傾き（約 2°）は落下に数えない
            while (step > 0f && next <= walked + step && next <= total - skipEnd && count < Max)
            {
                Vector3 c = Vector3.Lerp(path[i - 1], path[i], (next - walked) / step);
                // 落ちていく区間は小さな点にして、上がる区間と重なっても見分けられるようにする
                float k = falling ? 0.55f : 1f;
                Vector3 right = fullRight * k, up = fullUp * k;
                int v = count++ * 4;
                vertices[v] = c - right - up;
                vertices[v + 1] = c - right + up;
                vertices[v + 2] = c + right + up;
                vertices[v + 3] = c + right - up;
                next += spacing;
            }
            walked += step;
        }
        for (int v = count * 4; v < vertices.Length; v++) vertices[v] = path[0]; // 余りは 1 点につぶして隠す
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
    }
}
