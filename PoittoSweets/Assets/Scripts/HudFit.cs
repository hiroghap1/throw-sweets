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
    private float tall;

    private void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        tall = scaler.matchWidthOrHeight;
        Fit();
    }

    private void Update() => Fit();

    private void Fit()
    {
        Vector2 basis = scaler.referenceResolution;
        float match = Screen.width * basis.y > Screen.height * basis.x ? 1f : tall;
        if (!Mathf.Approximately(scaler.matchWidthOrHeight, match)) scaler.matchWidthOrHeight = match;
    }
}
