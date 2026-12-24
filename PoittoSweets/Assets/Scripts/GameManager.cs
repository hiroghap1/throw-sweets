using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("ゲームオーバー判定")]
    [Tooltip("発射ラインの Z 座標。これより手前に着地スイーツが滞留したらアウト")]
    public float lineZ = -1.8f;
    [Tooltip("投げた直後は判定から除外する秒数（ラインを通り過ぎるまで）")]
    public float graceAfterLaunch = 1f;
    [Tooltip("ライン越えの合計がこの秒数になったらゲームオーバー")]
    public float overDuration = 1.5f;
    [Tooltip("危ないときに光って太くなる発射ライン")]
    public Renderer launchLine;

    [Header("コンボ")]
    [Tooltip("この秒数以内の連続合成でコンボ継続")]
    public float comboWindow = 3f;
    public float comboStep = 0.5f;
    public float comboMax = 3f;

    [Header("UI")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;
    public TextMeshProUGUI gameOverText;
    public NextPreview nextPreview;

    public bool IsGameOver { get; private set; }

    private int score;
    private float overTimer;
    private float shownDanger = -1f;
    private Vector3 lineScale;
    private MaterialPropertyBlock lineBlock;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private int comboCount;
    private float lastMergeTime = -999f;

    private void Awake() => Instance = this;

    public void AddScore(int amount)
    {
        score += amount;
        scoreText.text = score.ToString("N0");
    }

    public void AddMergeScore(int baseScore)
    {
        comboCount = Time.time - lastMergeTime <= comboWindow ? comboCount + 1 : 1;
        lastMergeTime = Time.time;
        float mult = Mathf.Min(1f + comboStep * (comboCount - 1), comboMax);
        AddScore(Mathf.RoundToInt(baseScore * mult));

        if (comboCount >= 2)
        {
            comboText.text = $"×{mult:0.0}";
            comboText.gameObject.SetActive(true);
        }
    }

    public void ShowNext(SweetData next, int variant)
    {
        if (nextPreview != null) nextPreview.Show(next, variant);
    }

    private void Update()
    {
        if (IsGameOver)
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
        if (comboText.gameObject.activeSelf && Time.time - lastMergeTime > comboWindow)
            comboText.gameObject.SetActive(false);

        CheckGameOver();
    }

    private void CheckGameOver()
    {
        bool anyOverLine = false;
        foreach (var sweet in SweetController.All)
        {
            if (!sweet.Launched || sweet.TimeSinceLaunch < graceAfterLaunch) continue;
            // 中心ではなく「ボールの手前端」で判定（大きいボールは壁があるため中心がラインまで届かない）
            if (sweet.transform.position.z - sweet.data.radius < lineZ)
            {
                anyOverLine = true;
                break;
            }
        }

        // ぶつかって一瞬だけ押し戻されても帳消しにせず、ゆっくり減らす。越えたまま遊び続けられないようにするため
        overTimer = Mathf.Max(0f, overTimer + (anyOverLine ? Time.deltaTime : -0.5f * Time.deltaTime));
        ShowDanger(anyOverLine ? Mathf.Clamp01(overTimer / overDuration) : 0f);
        if (overTimer >= overDuration)
        {
            IsGameOver = true;
            gameOverText.gameObject.SetActive(true);
            SoundPlayer.GameOver();
        }
    }

    // 越えている間はラインを点滅させ、もうすぐ終わることを知らせる
    private void ShowDanger(float level)
    {
        if (launchLine == null || Mathf.Approximately(level, shownDanger)) return;
        if (shownDanger < 0f) lineScale = launchLine.transform.localScale;
        shownDanger = level;
        float pulse = level <= 0f ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.time * 22f);
        launchLine.transform.localScale = new Vector3(lineScale.x, lineScale.y * (1f + (level > 0f ? 0.8f : 0f) + pulse * 0.8f), lineScale.z);
        lineBlock ??= new MaterialPropertyBlock();
        lineBlock.SetColor(BaseColor, Color.Lerp(Color.white, new Color(1.6f, 0.3f, 0.35f), pulse));
        launchLine.SetPropertyBlock(lineBlock);
    }
}
