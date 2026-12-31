using UnityEngine;
using UnityEngine.InputSystem;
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

    public TitleView title;
    public Zukan zukan;
    public StoryBook book;
    public StoryShelf shelf;
    [Tooltip("「ステージへ」。遊びによって「ねこを えらぶ」「タイトルへ」になる")]
    public TMPro.TextMeshProUGUI menuLabel;

    private static PauseMenu instance;

    private void Awake()
    {
        instance = this;
        SetPaused(false);
        menuLabel.text = StageFlow.MenuLabel;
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
        if (StageFlow.Instance.encore.panel.activeSelf) return;
        menuLabel.text = Finishing ? PartnerMode.Stop : StageFlow.MenuLabel;
        SetPaused(true);
    }

    public void Resume() => SetPaused(false);

    // Android の「戻る」。キーボードの Esc として届く。キーボードは最初に押された瞬間に作られるので、
    // 毎コマ見に行く方法（wasPressedThisFrame）だと 1 回目を取りこぼす
    private InputAction back;

    private void OnEnable()
    {
        back ??= new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
        back.performed += OnBack;
        back.Enable();
    }

    private void OnDisable()
    {
        back.performed -= OnBack;
        back.Disable();
    }

    private void OnBack(InputAction.CallbackContext _)
    {
        UiSound.Play(UiSound.Kind.Back);
        Back();
    }

    /// <summary>パネルの × と、Android の「戻る」。1 つ前へ戻る: プレゼント・お話・本だな・ずかん・あそびかた・相方選び・スタンプカード・お店・チョコの箱・このアプリについて・遊び方を選ぶ画面 → 閉じる、メニュー → 再開、遊んでいる間 → メニュー、「もうちょっと！」 → 結果、説明・結果 → 選択、選択 → タイトル、タイトル → アプリを閉じる</summary>
    public void Back()
    {
        var flow = StageFlow.Instance;
        if (flow.items.giftPanel.activeSelf)
        {
            if (flow.items.giftOk.activeSelf) flow.items.GiftOk();
        }
        else if (book.panel.activeSelf) book.Close();
        else if (shelf.panel.activeSelf) shelf.Close();
        else if (zukan.panel.activeSelf) zukan.Close();
        else if (title.about.panel.activeSelf) title.about.Close();
        else if (title.howToPanel.activeSelf) title.CloseHowTo();
        else if (title.picker.panel.activeSelf) title.picker.Close();
        else if (title.stamps.panel.activeSelf) title.stamps.Close();
        else if (title.shops.panel.activeSelf) title.shops.Close();
        else if (title.choco.panel.activeSelf) title.choco.Close();
        else if (flow.modes.panel.activeSelf) flow.modes.Close();
        else if (IsPaused) Resume();
        else if (StageFlow.Current == StageFlow.Title) Application.Quit();
        else if (StageFlow.Current == StageFlow.Select) flow.ToTitle();
        else if (flow.encore.panel.activeSelf) flow.encore.Decline();
        else if (flow.introPanel.activeSelf || flow.resultPanel.activeSelf) flow.ToSelect();
        else Pause();
    }

    public void Retry()
    {
        SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>おねだりで 1 こでも届けていれば、やめるときも結果の画面を出す（仲良しのハートとプレゼントを受け取れるように）</summary>
    private static bool Finishing => StageFlow.Current == StageFlow.Partner && PartnerMode.Instance.Served > 0;

    public void ToStages()
    {
        SetPaused(false);
        if (Finishing) GameManager.Instance.End(false, PartnerMode.Over);
        else StageFlow.Instance.ToSelect();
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
