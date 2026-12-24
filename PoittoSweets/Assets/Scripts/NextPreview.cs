using UnityEngine;

/// <summary>
/// NEXT 枠用の 3D プレビュー。画面外の遠い場所に次スイーツの Prefab を置き、
/// 専用カメラで RenderTexture に描く（HUD の RawImage が表示する）。
/// </summary>
public class NextPreview : MonoBehaviour
{
    [Tooltip("プレビュー用スイーツを置く位置（メインカメラの視野外）")]
    public Transform anchor;
    public Camera previewCamera;
    [Tooltip("表示上の直径（ティアに関係なく一定）")]
    public float displayDiameter = 1f;

    private GameObject current;

    public void Show(SweetData data, int variant = 0)
    {
        if (current != null) SafeDestroy(current);
        current = null;
        if (data == null || data.prefab == null || anchor == null) return;

        current = Instantiate(data.prefab, anchor.position, Quaternion.identity, anchor);
        current.name = "NextPreview_" + data.name;
        // 背の高いお菓子は、枠に収まるように縮めて中央へ下げる
        var art = current.GetComponentInChildren<SweetFace>();
        float top = art != null && art.IsSprite ? art.spriteTop : SweetFace.SpriteFoot;
        float size = displayDiameter / Mathf.Max(1f, top + SweetFace.SpriteFoot);
        current.transform.localScale = Vector3.one * size;
        current.transform.position += Vector3.down * ((top - SweetFace.SpriteFoot) * 0.5f * size);

        // ゲーム側の処理（物理・合成・ゲームオーバー判定）から切り離す
        foreach (var c in current.GetComponentsInChildren<Collider>()) c.enabled = false;
        if (current.TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
        if (current.TryGetComponent(out SweetController sc)) SafeDestroy(sc);
        foreach (var shadow in current.GetComponentsInChildren<SweetShadow>()) SafeDestroy(shadow.gameObject); // カウンター用の影
        foreach (var face in current.GetComponentsInChildren<SweetFace>())
        {
            face.targetCamera = previewCamera;
            face.SetVariant(variant);
        }
    }

    // エディタ（非 Play）から呼ばれた場合は即時破棄（ルック確認ショット用）
    private static void SafeDestroy(Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}
