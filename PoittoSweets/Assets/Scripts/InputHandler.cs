using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour
{
    public SweetSpawner spawner;
    public GuideDots guideDots;
    public LineRenderer landingRing;

    [Header("移動・角度（画面幅・高さ全体のドラッグを基準にした倍率。解像度非依存）")]
    public float moveRange = 1.35f;
    [Tooltip("発射位置での左右の壁までの距離。大きいお菓子が画面外や壁に入らないように使う")]
    public float launchHalfWidth = 1.42f;
    public float moveGain = 1.2f;
    public float angleMin = 20f;
    public float angleMax = 70f;
    public float angleGain = 1.5f;

    [Header("投げ")]
    public float throwSpeed = 7.8f;

    private float angle = 45f;
    private bool dragging;

    private void Update()
    {
        if (GameManager.Instance == null) return; // Play 中の再コンパイル等で参照が消えた場合の保険
        if (GameManager.Instance.IsGameOver)
        {
            SetGuideVisible(false);
            return;
        }

        bool hasSweet = spawner.Current != null;
        SetGuideVisible(hasSweet);
        if (hasSweet)
        {
            ClampToCounter();
            ShowGuide(spawner.Current.transform.position, spawner.Current.data.radius, Camera.main);
        }

        if (PauseMenu.IsPaused)
        {
            dragging = false;
            return;
        }

        var pointer = Pointer.current;
        if (pointer == null || !hasSweet) return;

        if (pointer.press.wasPressedThisFrame) dragging = !PauseMenu.IsOverPauseButton(pointer.position.ReadValue());

        if (dragging && pointer.press.isPressed)
        {
            Vector2 delta = pointer.delta.ReadValue();
            Vector3 p = transform.position;
            p.x += delta.x / Screen.width * moveRange * 2f * moveGain;
            transform.position = p;
            ClampToCounter();
            angle = Mathf.Clamp(angle + delta.y / Screen.height * (angleMax - angleMin) * angleGain, angleMin, angleMax);
        }

        if (dragging && pointer.press.wasReleasedThisFrame)
        {
            dragging = false;
            spawner.Throw(ThrowVelocity());
        }
    }

    // お菓子が入れ替わって大きくなったときも、壁の内側に収める
    private void ClampToCounter()
    {
        Vector3 p = transform.position;
        float limit = Mathf.Min(moveRange, launchHalfWidth - spawner.Current.data.radius);
        p.x = Mathf.Clamp(p.x, -limit, limit);
        transform.position = p;
    }

    private Vector3 ThrowVelocity()
    {
        float rad = angle * Mathf.Deg2Rad;
        return new Vector3(0f, Mathf.Sin(rad), Mathf.Cos(rad)) * throwSpeed;
    }

    // カウンター天面の高さ（傾斜 2°、z=-2.0 で y=0.14）
    public const float SlopeDegrees = 2f;
    public static float SurfaceY(float z) => 0.14f - (z + 2.0f) * Mathf.Tan(SlopeDegrees * Mathf.Deg2Rad);

    private void SetGuideVisible(bool on)
    {
        guideDots.gameObject.SetActive(on);
        landingRing.enabled = on;
    }

    /// <summary>sweet = 保持中のお菓子の中心、r = 半径（ルック確認ショットからも呼ぶ）</summary>
    public void ShowGuide(Vector3 sweet, float r, Camera cam)
    {
        // 放物線は着地点の計算のみに使い、表示は「面に沿ったガイド線 + 着地リング」
        // （正面投げの放物線は真後ろ視点では縦棒に潰れて見えないため）
        Vector3 p = sweet;
        Vector3 vel = ThrowVelocity();

        const float dt = 0.02f;
        for (int i = 0; i < 300; i++)
        {
            vel += Physics.gravity * dt;
            p += vel * dt;
            if (vel.y < 0f && p.y <= SurfaceY(p.z) + r) break;
            if (p.z > 7.7f) break;
        }

        const float hover = 0.04f;
        Vector3 start = sweet;
        start.z += r;
        start.y = SurfaceY(start.z) + hover;
        var end = new Vector3(p.x, SurfaceY(p.z) + hover, p.z);

        float ring = r * 1.3f;
        // 点線はリングの手前の縁で止める
        guideDots.Show(start, Vector3.MoveTowards(end, start, ring + 0.12f), cam);

        int seg = landingRing.positionCount;
        for (int i = 0; i < seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            landingRing.SetPosition(i, end + new Vector3(Mathf.Cos(a) * ring, 0.01f, Mathf.Sin(a) * ring));
        }
    }
}
