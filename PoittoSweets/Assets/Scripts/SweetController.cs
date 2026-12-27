using System.Collections.Generic;
using UnityEngine;

public class SweetController : MonoBehaviour
{
    public static readonly List<SweetController> All = new();

    public SweetData data;

    /// <summary>合体の途中。ライン越えにも、点線のじゃまにも数えない</summary>
    [HideInInspector] public bool isMerging;

    /// <summary>はちみつの上で合わさってできた。つるつるなので、もうはちみつには止まらない</summary>
    [HideInInspector] public bool glazed;

    /// <summary>くるくるお皿に乗っている。動きはお皿（SpinPlate）が決める</summary>
    [HideInInspector] public bool riding;

    /// <summary>にじいろマカロン。どのお菓子とも合体する</summary>
    public bool Wild => data.tier == 0;

    public bool Launched { get; private set; }
    public float TimeSinceLaunch => Launched ? Time.time - launchTime : 0f;

    private float launchTime;
    private SweetFace face;

    private Rigidbody rb;
    private bool touched; // ほかのお菓子に触れたことがある

    // 球どうしは大きさが違うと斜め上へ弾き合う。絵は平面なので、それが「思いもよらない方向」に見える。
    // 触れたあとの動きを、奥へ寄りながら軽く押し合う範囲に収める
    private const float MaxRise = 0.6f, MaxSide = 2f, MaxBack = 0.8f, SideDamping = 2.5f;

    private void Awake()
    {
        face = GetComponentInChildren<SweetFace>();
        rb = GetComponent<Rigidbody>();
        rb.maxDepenetrationVelocity = 1f; // Prefab には保存されない値なので、ここで毎回入れる
    }

    private void FixedUpdate() => Calm();

    private void Calm()
    {
        if (!touched || riding || rb.isKinematic) return;
        Vector3 v = rb.linearVelocity;
        v.x = Mathf.Clamp(v.x * Mathf.Exp(-SideDamping * Time.fixedDeltaTime), -MaxSide, MaxSide);
        v.y = Mathf.Min(v.y, MaxRise);
        v.z = Mathf.Max(v.z, -MaxBack);
        rb.linearVelocity = v;
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private bool thrown; // 手から投げたもの（合成でできたものは false）

    /// <summary>byHand = 手から投げた。合成でカウンターに出たものは false</summary>
    public void OnLaunched(bool byHand = false)
    {
        thrown = byHand;
        Launched = true;
        launchTime = Time.time;
        if (face != null) face.SetSurprised(true); // 飛んでいる間はびっくり顔
    }

    private float trail;

    private void Update()
    {
        // 飛んでいる間、キラキラの尾を引く
        if (Launched && (!touched && thrown && TimeSinceLaunch < 1.4f || glazed && TimeSinceLaunch < 1.1f) && MergeEffect.Instance != null && rb.linearVelocity.sqrMagnitude > (glazed ? 1f : 9f))
            for (trail += Time.deltaTime; trail > 0.025f; trail -= 0.025f) MergeEffect.Instance.Trail(transform.position, data.radius, Camera.main);

        // 万一カウンター外へ落ちたときの保険
        if (transform.position.y < -5f) Destroy(gameObject);
    }

    private void OnCollisionStay(Collision collision)
    {
        CalmDown();
        TouchCake(collision);
    }

    // 大きなケーキが、奥のケーキに触れた → パーティー
    private void TouchCake(Collision collision)
    {
        if (!MergeSystem.Instance.Festive(data) || !collision.gameObject.TryGetComponent(out BackCake cake)) return;
        if (Mathf.Abs(transform.position.x) < cake.halfWidth + data.radius * 0.5f) MergeSystem.Instance.Feed(this);
    }

    // 着地したら通常顔に戻る。投げた瞬間はまだカウンターに触れているので、その接触は数えない
    private void CalmDown()
    {
        if (Launched && face != null && TimeSinceLaunch > 0.15f) face.SetSurprised(false);
    }

    // お菓子どうしと仕掛けは「ぽんっ」、カウンターは「ぽふっ」。合体する相手なら合成の音が鳴るので、ここでは鳴らさない
    private void PlayHit(Collision collision, Obstacle obstacle)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (obstacle != null && obstacle.OnHit(this, speed)) return;
        if (collision.gameObject.TryGetComponent(out BackCake cake) && cake.Hit(transform.position.x, speed))
        {
            SoundPlayer.Bump(data.tier, speed);
            return;
        }
        bool sweet = collision.gameObject.TryGetComponent(out SweetController other);
        if (sweet && other.Launched && Matches(other)) return;
        if (sweet || obstacle != null) SoundPlayer.Bump(data.tier, speed);
        else SoundPlayer.Land(data.radius, speed);
    }

    // 合体できる組み合わせか。にじいろどうしは合体しない
    private bool Matches(SweetController other) => Wild || other.Wild ? Wild != other.Wild : other.data.tier == data.tier;

    private void OnCollisionEnter(Collision collision)
    {
        if (Launched && face != null)
        {
            CalmDown();
            if (collision.relativeVelocity.magnitude > 1.5f) face.Impact(); // 強くぶつかるとギュッ
        }

        TouchCake(collision);
        var obstacle = collision.gameObject.GetComponent<Obstacle>();
        // 投げた瞬間のカウンターとの接触は数えない
        if (Launched && !isMerging && TimeSinceLaunch > 0.15f) PlayHit(collision, obstacle);

        if (Launched && obstacle != null)
        {
            touched = true; // 仕掛けに当たったときも、大きく跳ね返らない
            Calm();
        }
        if (!collision.gameObject.TryGetComponent(out SweetController other)) return;
        if (Launched && other.Launched)
        {
            touched = true;
            Calm();
        }
        if (!Matches(other)) return;
        if (!Launched || !other.Launched) return;
        if (isMerging || other.isMerging) return;
        // 衝突は両側で発火するため、片側だけが合成を処理する
        if (GetInstanceID() > other.GetInstanceID()) return;
        MergeSystem.Instance.Merge(this, other);
    }
}
