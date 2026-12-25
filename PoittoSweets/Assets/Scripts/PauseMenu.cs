using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>一時停止メニュー。ポーズ中は時間を止め、投げる操作も受け付けない。</summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Tooltip("ポーズ中だけ出す画面（暗幕 + メニュー）")]
    public GameObject panel;
    [Tooltip("この範囲から始まった指の動きは、投げる操作として扱わない")]
    public RectTransform pauseButton;
    [Tooltip("同じく、投げる操作として扱わない範囲（NEXT の入れ替えとアイテム）")]
    public RectTransform[] otherButtons;

    private static PauseMenu instance;

    private void Awake()
    {
        instance = this;
        SetPaused(false);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        IsPaused = false;
        Time.timeScale = 1f;
    }

    public void Pause()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        SetPaused(true);
    }

    public void Resume() => SetPaused(false);

    public void Retry()
    {
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ToStages()
    {
        SetPaused(false);
        StageFlow.Instance.ToSelect();
    }

    private void SetPaused(bool on)
    {
        IsPaused = on;
        Time.timeScale = on ? 0f : 1f;
        panel.SetActive(on);
    }

    public static bool IsOverButton(Vector2 screenPoint) =>
        instance != null && (Contains(instance.pauseButton, screenPoint) || System.Array.Exists(instance.otherButtons, rt => Contains(rt, screenPoint)));

    private static bool Contains(RectTransform rt, Vector2 screenPoint)
    {
        if (rt == null || !rt.gameObject.activeInHierarchy) return false;
        var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPoint, cam);
    }
}
