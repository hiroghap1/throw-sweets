using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 指の動きを「投げ方」に変える。
///   左右: お菓子の位置と投げる向き。カウンターは奥ほど広いので、端へ寄せるほど外向きに投げる
///   上下: 投げ方。いちばん下は地面をすべらせ、上へ行くほど高く飛ばす
/// </summary>
public class InputHandler : MonoBehaviour
{
    public SweetSpawner spawner;
    public GuideDots guideDots;
    public LineRenderer landingRing;

    [Header("左右")]
    [Tooltip("発射位置での左右の壁までの距離。大きいお菓子が画面外や壁に入らないように使う")]
    public float launchHalfWidth = 1.42f;
    [Tooltip("奥での左右の壁までの距離と、そこまでの奥行き。端に寄せたときの狙い先")]
    public float farHalfWidth = FarHalfWidth;
    public float farZ = 5.5f;

    [Header("指の動きの量（画面の幅・高さいっぱいに動かしたときの変化量）")]
    public float moveGain = 2.2f;
    public float liftGain = 3.0f;

    [Header("投げ方")]
    [Tooltip("lift がこれより小さいと、飛ばさずに地面をすべらせる")]
    public float slideBelow = 0.22f;
    public float slideSpeed = 7.6f;
    public float angleMin = 20f;
    public float angleMax = 60f;
    public float speedLow = 7.2f;
    public float speedHigh = 8.6f;

    /// <summary>奥のほう（z = 2.3 より先）の、まん中から壁までの距離</summary>
    public const float FarHalfWidth = 2.45f;

    /// <summary>-1 = 左端、1 = 右端</summary>
    public float Aim { get; private set; }
    /// <summary>0 = 地面をすべらせる、1 = いちばん高く飛ばす</summary>
    public float Lift { get; private set; } = 0.5f;

    /// <summary>指で動かしている最中</summary>
    public bool Dragging => dragging;

    private bool dragging;
    private bool released; // 指を離した。まだ投げられないとき（SweetSpawner.Ready）は、投げられるようになったら飛んでいく
    private SweetController guided; // ガイドを出しているお菓子と、その絵の高さ
    private float guidedTop;
    private readonly List<Vector3> path = new();

    public void SetAim(float aim, float lift)
    {
        Aim = Mathf.Clamp(aim, -1f, 1f);
        Lift = Mathf.Clamp01(lift);
    }

    private void Update()
    {
        if (GameManager.Instance == null) return; // Play 中の再コンパイル等で参照が消えた場合の保険
        if (GameManager.Instance.IsGameOver)
        {
            SetGuideVisible(false);
            return;
        }

        bool hasSweet = spawner.Current != null;
        SetGuideVisible(hasSweet && !StageFlow.Instance.encore.Busy && !PauseMenu.IsPaused); // ポーズのパネルより手前に描かれるので、消しておく

        if (PauseMenu.IsPaused || StageFlow.Instance.encore.Busy) dragging = released = false;
        else ReadPointer(hasSweet);

        if (spawner.Current != null)
        {
            PlaceLauncher();
            float r = spawner.Current.data.radius;
            if (guided != spawner.Current)
            {
                guided = spawner.Current;
                var art = guided.GetComponentInChildren<SweetFace>();
                guidedTop = art != null && art.IsSprite ? art.spriteTop : SweetFace.SpriteFoot;
            }
            ShowGuide(transform.position + Vector3.up * r, r, Camera.main, guidedTop);
        }
    }

    private void ReadPointer(bool hasSweet)
    {
        var pointer = Pointer.current;
        if (pointer == null || (!hasSweet && !TimeAttack.On)) return; // タイムアタックでは、次のお菓子が出る前から、ねらい始められる

        Vector2 position = pointer.position.ReadValue();
        if (pointer.press.wasPressedThisFrame)
        {
            dragging = !PauseMenu.IsOverButton(position);
            if (dragging) released = false; // 飛んでいく前に触れば、ねらい直せる
        }

        if (dragging && pointer.press.isPressed)
        {
            Vector2 from = position - pointer.delta.ReadValue();
            SetAim(Drag(Aim, -1f, 1f, from.x, position.x, Screen.width, moveGain),
                Drag(Lift, 0f, 1f, from.y, position.y, Screen.height, liftGain));
        }

        if (dragging && pointer.press.wasReleasedThisFrame)
        {
            dragging = false;
            released = hasSweet;
        }
        if (released && hasSweet && spawner.Ready)
        {
            released = false;
            PlaceLauncher();
            spawner.Throw(ThrowVelocity(spawner.Current.data.radius));
        }
    }

    /// <summary>
    /// 指の動きを値に足す。指の先に残っている画面が狭いときは動きを増やし、
    /// どこから触り始めても、画面の端に着くまでに必ず限界まで動かせるようにする。
    /// </summary>
    public static float Drag(float value, float min, float max, float from, float to, float screen, float gain)
    {
        float delta = to - from;
        if (Mathf.Approximately(delta, 0f)) return value;
        float margin = screen * 0.06f; // 画面のふちは触りにくいので、その手前で着くように
        float room = Mathf.Max(delta > 0f ? screen - margin - from : from - margin, 1f);
        float left = delta > 0f ? max - value : value - min;
        float rate = Mathf.Max(gain / screen, left / room);
        return Mathf.Clamp(value + delta * rate, min, max);
    }

    /// <summary>左右の位置を反映する。お菓子が入れ替わって大きくなっても、壁の内側に収まる</summary>
    public void PlaceLauncher()
    {
        Vector3 p = transform.position;
        p.x = Aim * (launchHalfWidth - spawner.Current.data.radius);
        transform.position = p;
    }

    public Vector3 ThrowVelocity(float r)
    {
        float near = Aim * (launchHalfWidth - r), far = Aim * (farHalfWidth - r - 0.1f);
        Vector3 forward = new Vector3(far - near, 0f, farZ - transform.position.z).normalized;
        if (Lift < slideBelow) return forward * slideSpeed;

        float t = Mathf.InverseLerp(slideBelow, 1f, Lift);
        float rad = Mathf.Lerp(angleMin, angleMax, t) * Mathf.Deg2Rad;
        return (forward * Mathf.Cos(rad) + Vector3.up * Mathf.Sin(rad)) * Mathf.Lerp(speedLow, speedHigh, t);
    }

    // カウンター天面の高さ（傾斜 2°、z=-2.0 で y=0.14）
    public const float SlopeDegrees = 2f;
    public static float SurfaceY(float z) => 0.14f - (z + 2.0f) * Mathf.Tan(SlopeDegrees * Mathf.Deg2Rad);

    /// <summary>地面をすべるときの減速（m/s²）。お菓子とカウンターの摩擦に合わせた値</summary>
    public const float SlideDeceleration = 0.9f;

    /// <summary>
    /// お菓子を奥へ寄せる力。重力を奥へ傾け、投げたものがケーキ側から詰まっていくようにする（スイカゲームの「底」）。
    /// 0 にすると、投げた場所で止まる以前の動きに近づく（そのときは SweetPhysics の摩擦を 0.3、SlideDeceleration を 4 に戻す）。
    /// </summary>
    public const float PullDegrees = 10f;
    public static Vector3 Gravity => Quaternion.Euler(-PullDegrees, 0f, 0f) * Vector3.down * 9.81f;

    private void Awake() => Physics.gravity = Gravity;

    private void SetGuideVisible(bool on)
    {
        guideDots.gameObject.SetActive(on);
        landingRing.enabled = on;
    }

    private static bool Touches(Vector3 p, float r)
    {
        foreach (var s in SweetController.All)
        {
            if (!s.Launched || s.isMerging || s.TimeSinceLaunch < 0.5f) continue; // いま投げたばかりのものは通り過ぎるまで無視
            float d = s.data.radius + r;
            if ((s.transform.position - p).sqrMagnitude < d * d) return true;
        }
        foreach (var o in Obstacle.All)
            if (o.StopsGuide && (o.transform.position - p).magnitude < o.Radius + r) return true;
        return false;
    }

    /// <summary>
    /// 通り道に点線、落ちる（止まる）場所にリングを出す。sweet = 保持中のお菓子の中心、r = 半径、top = 絵の上端（直径比）。
    /// 点線はお菓子の手前に描くので、手持ちの顔にかからないよう、絵の上端を過ぎたところから始める。
    /// 途中でほかのお菓子に当たるなら、そこで止める。ルック確認ショットからも呼ぶ。
    /// </summary>
    public void ShowGuide(Vector3 sweet, float r, Camera cam, float top = SweetFace.SpriteFoot)
    {
        const float dt = 0.02f;
        const float hover = 0.04f;
        Vector3 p = sweet, vel = ThrowVelocity(r);
        bool slide = vel.y <= 0f;
        path.Clear();
        for (int i = 0; i < 300; i++)
        {
            path.Add(slide ? new Vector3(p.x, SurfaceY(p.z) + hover, p.z) : p);
            if (slide)
            {
                float speed = vel.magnitude - SlideDeceleration * dt;
                if (speed <= 0f) break;
                vel = vel.normalized * speed;
            }
            else
            {
                vel += Gravity * dt;
            }
            p += vel * dt;
            if (!slide && vel.y < 0f && p.y <= SurfaceY(p.z) + r) break;
            if (p.z > 8.05f - r || Touches(p, r)) break;
            if (slide && SpinPlate.Free(new Vector3(p.x, SurfaceY(p.z) + r, p.z), r, spawner.Current != null ? spawner.Current.data.tier : 1) is { } plate) // お皿のふちから少し入ったところで、回りはじめる
            {
                p += (plate.transform.position - p).normalized * 0.35f;
                break;
            }
            if (slide && Honey.Free(new Vector3(p.x, SurfaceY(p.z) + r, p.z), r, spawner.Current != null ? spawner.Current.data.tier : 1) is { } honey) // はちみつのまん中で止まる
            {
                p = new Vector3(honey.transform.position.x, p.y, honey.transform.position.z);
                break;
            }
        }

        var end = new Vector3(p.x, SurfaceY(p.z) + hover, p.z);
        float ring = r * 1.3f;
        float topY = cam.WorldToViewportPoint(sweet + cam.transform.up * (top * 2f * r)).y;
        float start = 0f;
        for (int i = 1; i < path.Count && cam.WorldToViewportPoint(path[i]).y < topY; i++) start += Vector3.Distance(path[i - 1], path[i]);
        guideDots.Show(path, start + 0.1f, slide ? ring + 0.12f : 0.1f, cam);

        int seg = landingRing.positionCount;
        for (int i = 0; i < seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            landingRing.SetPosition(i, end + new Vector3(Mathf.Cos(a) * ring, 0.01f, Mathf.Sin(a) * ring));
        }
    }
}
