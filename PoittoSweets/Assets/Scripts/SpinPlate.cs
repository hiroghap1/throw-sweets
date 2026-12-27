using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// カウンターの上で回る、メリーゴーランドのようなお皿。落ちてきたお菓子を 3 こまで乗せて回る。
/// 奥に埋もれないので、同じお菓子がいつでもねらえる。同じものどうしは、回りながら近づいて合わさる。
/// お皿の上で合わせると、のこりの投げる数が 1 つ増える。大きく育つと（MaxTier をこえると）、お皿をおりて奥へすべっていく。
/// 当たり判定は持たない。動きの計算は、計測用のボット（ShotOracle）と共通で使えるように静的な関数にしてある。
/// </summary>
public class SpinPlate : MonoBehaviour
{
    public static readonly List<SpinPlate> All = new();
    /// <summary>お皿の半径（m）</summary>
    public const float Radius = 1.12f;
    /// <summary>乗せられる、いちばん大きいお菓子（いちごロールまで）と、乗せられる数</summary>
    public const int MaxTier = 6, Seats = 3;
    /// <summary>おりるときに、奥へすべり出す速さ</summary>
    public const float SlipSpeed = 2.2f;
    private const float Loose = 0.35f;           // 押されて、これだけはみ出すと、おりる
    private const float Speed = 1.25f;           // 回る速さ（ラジアン/秒）。1 周 5 秒ほど
    private const float Seen = 1.07f;            // 乗ったお菓子が実際に回る速さ（摩擦で少し遅れる）。絵はこちらに合わせる
    private const float Chase = 1.2f;            // 同じものどうしが近づく速さ（ラジアン/秒）
    private const float Grip = 26f;              // お皿の動きになじむ強さ。弱いと、奥へ寄せる力に負けて、絵より遅れて回る
    private const float Home = 4f, MaxHome = 0.9f; // 決まった輪の上へ寄る速さ

    [Tooltip("回る絵と、回らない台とつや")]
    public Transform top, stand, gloss;
    /// <summary>絵の、お皿の厚み（m）</summary>
    public const float Thickness = 0.10f;
    [Tooltip("ペンギン。1 面に 1 羽だけ")]
    public Transform penguin;
    public SweetFace penguinFace;

    /// <summary>いま乗っているお菓子</summary>
    public readonly List<SweetController> Riders = new();
    /// <summary>乗せた回数と、のこりが増えた回数（自動テスト用）</summary>
    public static int RideCount, BonusCount;
    public const string Bonus = "のこり +1！";
    /// <summary>回る向き（上から見て 1 = 左回り）</summary>
    public float Way { get; private set; } = 1f;

    private Vector3 topSize;
    private float angle, whirl = -9f, joy = -9f;
    private Quaternion flat;

    public void Setup(float x, float z, int index)
    {
        transform.position = new Vector3(x, InputHandler.SurfaceY(z), z);
        Way = index % 2 == 0 ? 1f : -1f;
        flat = Quaternion.Euler(90f + InputHandler.SlopeDegrees, 0f, 0f);
        stand.rotation = gloss.rotation = flat;
        topSize = top.localScale;
        penguin.gameObject.SetActive(index == 0);
        penguin.position = transform.position + new Vector3(x > 0.3f ? -Radius - 0.22f : Radius + 0.22f, 0.40f, -0.35f);
        LateUpdate();
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    // ---- 動きの計算（ボットと共通） ----
    private static Vector2 Flat(Vector3 center, Vector3 p) => new(p.x - center.x, p.z - center.z);

    /// <summary>お皿が、このお菓子を乗せるか。飛びこえている間は乗せない</summary>
    public static bool Takes(Vector3 center, Vector3 p, float r, int tier) =>
        tier <= MaxTier && Flat(center, p).magnitude < Radius && p.y - r < InputHandler.SurfaceY(p.z) + 0.15f;

    /// <summary>乗っているお菓子が、まだお皿の上にいるか</summary>
    public static bool Keeps(Vector3 center, Vector3 p, int tier) => tier <= MaxTier && Flat(center, p).magnitude < Radius + Loose;

    /// <summary>回る輪の半径。大きいお菓子ほど内がわ</summary>
    public static float Orbit(float r) => Mathf.Clamp(Radius - r * 0.75f, 0.3f, 0.78f);

    /// <summary>乗っているお菓子の、次の速さ。mate = 近づく相手（同じお菓子）の場所</summary>
    public static Vector3 Turn(Vector3 center, float way, Vector3 p, float r, Vector3 v, Vector3? mate, float dt)
    {
        Vector2 d = Flat(center, p);
        float far = d.magnitude;
        Vector2 dir = far > 0.02f ? d / far : Vector2.down, side = new Vector2(-dir.y, dir.x);
        float spin = Speed * way;
        if (mate is { } m)
        {
            Vector2 to = Flat(center, m);
            if (to.magnitude > 0.02f) spin += Chase * Mathf.Sign(Vector2.SignedAngle(d, to)); // 近いほうの回り方で
        }
        Vector2 want = side * (spin * Mathf.Max(far, 0.25f)) + dir * Mathf.Clamp((Orbit(r) - far) * Home, -MaxHome, MaxHome);
        float k = Mathf.Exp(-Grip * dt);
        return new Vector3(Mathf.Lerp(want.x, v.x, k), Mathf.Min(v.y, 0f), Mathf.Lerp(want.y, v.z, k));
    }

    /// <summary>投げる前の点線用: この場所をすべるお菓子を乗せる、空きのあるお皿</summary>
    public static SpinPlate Free(Vector3 p, float r, int tier)
    {
        foreach (var plate in All)
            if (plate.Riders.Count < Seats && Takes(plate.transform.position, p, r, tier)) return plate;
        return null;
    }

    /// <summary>このお菓子が乗っているお皿（乗っていなければ null）</summary>
    public static SpinPlate Under(SweetController s)
    {
        foreach (var plate in All)
            if (plate.Riders.Contains(s)) return plate;
        return null;
    }

    private void FixedUpdate()
    {
        Vector3 center = transform.position;
        for (int i = Riders.Count - 1; i >= 0; i--)
        {
            SweetController s = Riders[i];
            if (s != null && !s.isMerging && Keeps(center, s.transform.position, s.data.tier)) continue;
            if (s != null) s.riding = false;
            Riders.RemoveAt(i);
        }
        foreach (var s in SweetController.All)
        {
            if (Riders.Count >= Seats) break;
            if (!s.Launched || s.isMerging || s.riding || !Takes(center, s.transform.position, s.transform.localScale.x * 0.5f, s.data.tier)) continue;
            s.riding = true;
            Riders.Add(s);
            Board(s);
        }
        foreach (var s in Riders)
        {
            var rb = s.GetComponent<Rigidbody>();
            if (rb.isKinematic) continue;
            Vector3? mate = null;
            foreach (var o in Riders)
                if (o != s && o.data.tier == s.data.tier) mate = o.transform.position;
            rb.linearVelocity = Turn(center, Way, rb.position, s.transform.localScale.x * 0.5f, rb.linearVelocity, mate, Time.fixedDeltaTime);
        }
    }

    private void Board(SweetController s)
    {
        RideCount++;
        if (s.TimeSinceLaunch < 0.1f) return; // お皿の上で合わさって、できたばかり
        SoundPlayer.Spin();
        whirl = Time.time;
        penguinFace.Pop();
    }

    /// <summary>お皿の上で合わせた: のこりが 1 つ増える</summary>
    public void Celebrate(Vector3 at)
    {
        BonusCount++;
        whirl = joy = Time.time;
        penguinFace.Pop();
        StageFlow.Instance.GiveThrow();
        SoundPlayer.Star();
        var fx = UiFx.Instance;
        if (fx == null) return;
        fx.Burst(fx.FromWorld(at, Camera.main), 16, 620f, 52f);
        fx.Shout(Bonus, fx.FromWorld(transform.position, Camera.main) + Vector2.down * 270f, 1.1f);
        fx.Stream(fx.FromWorld(at, Camera.main), fx.FromUi(StageFlow.Instance.throwsText.rectTransform));
    }

    // お皿は、ゆっくり回りつづける。お菓子が乗った瞬間と合わさった瞬間は、くるんと速く回って、ふわっとはずむ
    private void LateUpdate()
    {
        float t = Time.time - whirl, rush = t < 1.2f ? Mathf.Exp(-t * 3.5f) : 0f;
        angle += Way * (Seen + 5f * rush) * Mathf.Rad2Deg * Time.deltaTime;
        top.rotation = flat * Quaternion.Euler(0f, 0f, angle);
        top.localScale = gloss.localScale = topSize * (1f + 0.05f * rush * Mathf.Sin(t * 18f));
        if (!penguin.gameObject.activeSelf) return;
        float hop = Mathf.Clamp01((Time.time - joy) / 0.9f);
        penguinFace.lift = Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2f)) * 0.22f;
        penguinFace.tilt = Mathf.Sin(Time.time * 2.6f) * 5f; // よちよち、左右にゆれる
    }
}
