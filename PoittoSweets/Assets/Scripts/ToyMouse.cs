using UnityEngine;

/// <summary>
/// カウンターを左右に走りまわる、ゼンマイのねずみ。すきまを狙って投げる。
/// お菓子や箱に近づくと向きを変えるので、お菓子を押しつぶすことはない。ぶつけられると、しばらく止まる。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ToyMouse : Obstacle
{
    public const float Size = 0.5f;
    private const float Gap = 0.04f, RestTime = 0.8f;

    public SweetFace face;

    public override float Radius => Size;
    public override bool StopsGuide => false;
    /// <summary>1 = 右へ、-1 = 左へ</summary>
    public int Direction { get; private set; } = 1;

    private Rigidbody rb;
    private float speed, reach, restUntil = -1f, steps;
    private bool moving;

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
        if (moving) steps += speed * Time.deltaTime * 7.5f;
        float swing = Mathf.Sin(steps);
        face.lift = moving ? Mathf.Abs(swing) * 0.05f : 0f;
        face.tilt = moving ? swing * 4f - Direction * 2f : Time.time < restUntil ? Mathf.Sin(Time.time * 46f) * 4f : 0f;
    }
}
