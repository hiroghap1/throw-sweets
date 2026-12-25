using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 9:16 より横に広い画面（タブレット、開いた折りたたみ）では、HUD の大きさを高さに合わせる。
/// 幅にも合わせると、縦に長いステージ選択が上下にはみ出すため。縦長のスマホでは何もしない。
/// </summary>
[RequireComponent(typeof(CanvasScaler))]
public class HudFit : MonoBehaviour
{
    private CanvasScaler scaler;
    private Canvas canvas;
    private float tall;

    private void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        canvas = GetComponent<Canvas>();
        tall = scaler.matchWidthOrHeight;
        Fit();
    }

    private void Update() => Fit();

    private void Fit()
    {
        Vector2 basis = scaler.referenceResolution;
        Rect screen = canvas.pixelRect;
        float match = screen.width * basis.y > screen.height * basis.x ? 1f : tall;
        if (!Mathf.Approximately(scaler.matchWidthOrHeight, match)) scaler.matchWidthOrHeight = match;
    }
}
