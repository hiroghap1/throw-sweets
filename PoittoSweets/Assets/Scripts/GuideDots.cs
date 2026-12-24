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

    /// <summary>start から end までワールド座標で点を並べる</summary>
    public void Show(Vector3 start, Vector3 end, Camera cam)
    {
        Init();
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Vector3 right = cam.transform.right * (size * 0.5f), up = cam.transform.up * (size * 0.5f);
        float length = Vector3.Distance(start, end);
        int count = Mathf.Clamp(Mathf.FloorToInt(length / spacing) + 1, 0, Max);
        for (int i = 0; i < Max; i++)
        {
            int v = i * 4;
            if (i >= count)
            {
                vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = start;
                continue;
            }
            Vector3 c = Vector3.MoveTowards(start, end, i * spacing);
            vertices[v] = c - right - up;
            vertices[v + 1] = c - right + up;
            vertices[v + 2] = c + right + up;
            vertices[v + 3] = c + right - up;
        }
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
    }
}
