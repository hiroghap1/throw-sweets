using UnityEngine;

/// <summary>
/// 9:16 より縦長の端末でも、カウンターの見える横幅が変わらないように縦画角を広げる。
/// 背景は上下に描き足してあるので、広げた分もそのまま絵でつながる。
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    /// <summary>背景の板を、絵の何倍の大きさにするか。はみ出した分は絵を折り返して埋める（22:9 の縦長から、開いた折りたたみまで足りる）</summary>
    public const float BackdropMargin = 1.5f;

    public float baseFieldOfView = 58f;
    public float baseAspect = 9f / 16f;

    private Camera cam;
    private float lastAspect = -1f;

    private void Awake() => Fit();

    private void Update() => Fit();

    public void Fit()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (Mathf.Approximately(cam.aspect, lastAspect)) return;
        lastAspect = cam.aspect;
        float widen = Mathf.Max(1f, baseAspect / cam.aspect);
        cam.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(baseFieldOfView * 0.5f * Mathf.Deg2Rad) * widen);
    }
}
