using System.Collections;
using UnityEngine;

/// <summary>
/// カウンターを左右に走りまわる、ゼンマイのねずみ。すきまを狙って投げる。
/// お菓子や箱に近づくと向きを変えるので、お菓子を押しつぶすことはない。ぶつけられると、しばらく止まる。
/// 大きなケーキが来ると、びっくりして逃げていく（動かない障害物のままだと、ケーキが引っかかって場所をふさぐ）。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ToyMouse : Obstacle
{
    public const float Size = 0.5f;
    private const float Gap = 0.04f, RestTime = 0.8f;
    /// <summary>これより大きいお菓子（デコレーションケーキから上）がそばに来ると、逃げる</summary>
    public const int ScaryTier = 9;
    private const float ScaryGap = 0.12f;

    public SweetFace face;

    public override float Radius => Size;
    public override bool StopsGuide => false;
    /// <summary>1 = 右へ、-1 = 左へ</summary>
    public int Direction { get; private set; } = 1;

    private Rigidbody rb;
    private float speed, reach, restUntil = -1f, steps;
    private bool moving, fleeing;

    /// <summary>index = 何ひき目か。となりのねずみと逆向きに走り出す</summary>
    public void Setup(float newSpeed, float z, int index)
    {
        rb = GetComponent<Rigidbody>();
        speed = newSpeed;
        reach = InputHandler.FarHalfWidth - Size - 0.08f;
        Direction = index % 2 == 0 ? 1 : -1;
        transform.position = new Vector3(-Direction * reach * 0.6f, InputHandler.SurfaceY(z) + Size, z);
        rb.position = transform.position;
        face.SetFlip(Direction > 0);
    }

    /// <summary>何にも邪魔されなければ、sec 秒後にいる場所（自動で遊ぶボットが使う）</summary>
    public Vector3 At(float sec)
    {
        Vector3 p = rb.position;
        float span = reach * 2f, along = Mathf.Repeat((Direction > 0 ? p.x + reach : span + reach - p.x) + speed * sec, span * 2f);
        p.x = (along < span ? along : span * 2f - along) - reach;
        return p;
    }

    private void FixedUpdate()
    {
        moving = false;
        if (fleeing) return;
        foreach (var s in SweetController.All)
        {
            if (!s.Launched || s.data.tier < ScaryTier || !Overlaps(rb.position, s.transform.position, s.transform.localScale.x * 0.5f, ScaryGap)) continue;
            StartCoroutine(Flee(s.transform.position.x > rb.position.x ? -1 : 1));
            return;
        }
        if (Time.time < restUntil) return;
        if (Blocked(Direction))
        {
            if (Blocked(-Direction)) return; // 両側をはさまれたら、その場で待つ
            Turn(-Direction);
        }
        Vector3 p = rb.position;
        p.x += Direction * speed * Time.fixedDeltaTime;
        if (Mathf.Abs(p.x) >= reach)
        {
            p.x = Mathf.Clamp(p.x, -reach, reach);
            Turn(p.x > 0f ? -1 : 1);
        }
        rb.MovePosition(p);
        moving = true;
    }

    // ぴょんと跳び上がってから、カウンターの外へ走っていく
    private IEnumerator Flee(int direction)
    {
        fleeing = true;
        GetComponent<Collider>().enabled = false;
        All.Remove(this);
        SoundPlayer.Squeak();
        Turn(direction);
        face.Impact(0.5f);
        face.Pop();
        Vector3 from = transform.position;
        rb.interpolation = RigidbodyInterpolation.None;
        const float hop = 0.28f, run = 0.6f;
        for (float t = 0f; t < hop + run; t += Time.deltaTime)
        {
            float k = Mathf.Max(0f, t - hop) / run;
            Vector3 p = from + Vector3.right * (direction * k * (InputHandler.FarHalfWidth + 2.2f - direction * from.x));
            p.y += Mathf.Sin(Mathf.Clamp01(t / hop) * Mathf.PI) * 0.35f;
            transform.position = p;
            face.lift = Mathf.Abs(Mathf.Sin(t * 30f)) * 0.06f;
            face.tilt = -direction * 6f;
            yield return null;
        }
        Destroy(gameObject);
    }

    private void Turn(int direction)
    {
        if (Direction == direction) return;
        Direction = direction;
        face.SetFlip(direction > 0);
    }

    private bool Blocked(int direction)
    {
        Vector3 p = rb.position;
        bool Ahead(Vector3 center, float radius) => (center.x - p.x) * direction > 0.05f && Overlaps(p, center, radius, Gap);
        foreach (var s in SweetController.All)
            if (s.Launched && Ahead(s.transform.position, s.data.radius)) return true;
        foreach (var o in All)
            if (o != this && Ahead(o.transform.position, o.Radius)) return true;
        return false;
    }

    public override bool OnHit(SweetController sweet, float hitSpeed)
    {
        if (hitSpeed < 1.2f || Time.time < restUntil) return false;
        restUntil = Time.time + RestTime;
        Turn(sweet.transform.position.x > transform.position.x ? -1 : 1); // 当たったほうと反対へ逃げる
        face.Impact(RestTime);
        face.Pop();
        SoundPlayer.Squeak();
        return true;
    }

    // カタカタ走る。止まっているときは、ゼンマイがふるえる
    private void Update()
    {
        if (fleeing) return;
        if (moving) steps += speed * Time.deltaTime * 7.5f;
        float swing = Mathf.Sin(steps);
        face.lift = moving ? Mathf.Abs(swing) * 0.05f : 0f;
        face.tilt = moving ? swing * 4f - Direction * 2f : Time.time < restUntil ? Mathf.Sin(Time.time * 46f) * 4f : 0f;
    }
}
