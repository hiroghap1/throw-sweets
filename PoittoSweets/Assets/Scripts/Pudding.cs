using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>道をふさぐ、ぷるぷるのプリン。お菓子をぶつけるたびに小さくなり、いちばん小さいときにぶつけると消える。</summary>
public class Pudding : Obstacle
{
    /// <summary>大きさごとの半径（あと 1 回 / 2 回 / 3 回）</summary>
    private static readonly float[] Radii = { 0.46f, 0.62f, 0.80f };
    /// <summary>これより弱く触れただけでは小さくならない（m/s）</summary>
    private const float MinSpeed = 0.9f;

    public SweetFace face;

    /// <summary>あと何回ぶつけると消えるか</summary>
    public int Left { get; private set; }
    public override float Radius => Radii[Mathf.Max(Left, 1) - 1];

    private readonly HashSet<SweetController> hits = new(); // 同じお菓子が続けて触れても、1 回だけ数える
    private Coroutine shrinking;

    public void Setup(int size, float x, float z)
    {
        Left = size;
        transform.position = new Vector3(x, 0f, z);
        Resize(Radius);
    }

    private void Resize(float radius)
    {
        Vector3 p = transform.position;
        transform.localScale = Vector3.one * (radius * 2f);
        transform.position = new Vector3(p.x, InputHandler.SurfaceY(p.z) + radius, p.z);
    }

    public override bool OnHit(SweetController sweet, float speed)
    {
        if (Left == 0 || speed < MinSpeed || !hits.Add(sweet)) return false;
        float from = transform.localScale.x * 0.5f;
        Left--;
        SoundPlayer.Jelly(Left);
        face.Impact();
        face.Pop();
        var fx = UiFx.Instance;
        if (fx != null) fx.Burst(fx.FromWorld(transform.position, Camera.main), Left == 0 ? 20 : 9, Left == 0 ? 560f : 400f, Left == 0 ? 56f : 42f);
        if (shrinking != null) StopCoroutine(shrinking);
        shrinking = StartCoroutine(Shrink(from));
        return true;
    }

    private IEnumerator Shrink(float from)
    {
        bool gone = Left == 0;
        if (gone)
        {
            GetComponent<Collider>().enabled = false; // 消えかけの間に、次のお菓子の邪魔をしない
            All.Remove(this);
            if (MergeEffect.Instance != null) MergeEffect.Instance.Play(transform.position, from, 4, Camera.main);
        }
        float to = gone ? 0.02f : Radius;
        const float sec = 0.28f;
        for (float t = 0f; t < sec; t += Time.deltaTime)
        {
            Resize(gone ? Mathf.Lerp(from, to, Mathf.Pow(t / sec, 2f)) : Mathf.LerpUnclamped(from, to, UiFx.Overshoot(t / sec)));
            yield return null;
        }
        if (gone) Destroy(gameObject);
        else Resize(to);
    }
}
