using System.Collections.Generic;
using UnityEngine;

/// <summary>カウンターの仕掛け（お菓子の箱・プリン・ゼンマイねずみ）に共通する部分。どれも球の当たり判定を持ち、お菓子に押されても動かない。</summary>
public abstract class Obstacle : MonoBehaviour
{
    public static readonly List<Obstacle> All = new();

    public abstract float Radius { get; }
    /// <summary>投げる前の点線を、ここで止めるか。動く仕掛けは、届くころには別の場所にいるので止めない</summary>
    public virtual bool StopsGuide => true;

    /// <summary>お菓子がぶつかった。自分で音を鳴らしたら true（お菓子の「ぽんっ」は鳴らさない）</summary>
    public virtual bool OnHit(SweetController sweet, float speed) => false;

    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);

    protected bool Overlaps(Vector3 at, Vector3 center, float radius, float gap) => (center - at).magnitude < Radius + radius + gap;
}
