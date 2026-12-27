using UnityEngine;
using UnityEngine.UI;

/// <summary>お菓子を注文するお客さんの猫。表情を切り替え、息をしたり、うれしいと跳ねたりする。</summary>
public class CatView : MonoBehaviour
{
    /// <summary>絵の並び（generate_cat_sprites.py の MOODS と同じ）</summary>
    public enum Mood { Wait, Blink, Happy, Eat, Sad, Want }

    [Tooltip("毛色ちがい。白 / 茶トラ / はちわれ")]
    public Texture2D[] coats;
    public RawImage art;
    public int coat;
    [Tooltip("ふだんの表情")]
    public Mood mood = Mood.Wait;

    /// <summary>なでる指のほうへ、頭をかたむける（-1 = 左 〜 1 = 右）</summary>
    public float Lean { get; set; }
    /// <summary>なでられて、気持ちよさにとろける（0〜1）</summary>
    public float Rub { get; set; }

    private Mood flash, posed;
    private float flashUntil = -1f, hopStart = -9f, popStart = -9f, blinkAt, phase;
    private Vector2 home;
    private bool ready;

    private const float HopTime = 0.34f;
    private const int Hops = 2;

    /// <summary>食べる口の場所</summary>
    public Vector3 Mouth
    {
        get
        {
            Rect r = art.rectTransform.rect;
            return art.rectTransform.TransformPoint(new Vector3(r.xMin + r.width * 0.5f, r.yMin + r.height * 0.37f));
        }
    }

    private void Awake()
    {
        home = art.rectTransform.anchoredPosition;
        phase = Random.Range(0f, 6f);
        blinkAt = Time.time + Random.Range(1f, 4f);
        ready = true;
    }

    public void Set(int newCoat, Mood newMood)
    {
        coat = newCoat;
        mood = newMood;
        Draw(mood);
    }

    /// <summary>しばらくだけ別の表情をする</summary>
    public void Show(Mood m, float seconds)
    {
        flash = m;
        flashUntil = Time.time + seconds;
    }

    public void Hop() => hopStart = Time.time;

    private void OnEnable() => Draw(mood);

    private void Update()
    {
        if (!ready) return;
        Mood now = Time.time < flashUntil ? flash : mood;
        if (now is Mood.Wait or Mood.Want)
        {
            if (Time.time > blinkAt + 0.13f) blinkAt = Time.time + Random.Range(1.8f, 4.5f);
            else if (Time.time > blinkAt) now = Mood.Blink;
        }
        Draw(now);
        // ポーズが変わる瞬間に、ぷるんと弾ませる（絵の切り替わりを自然に見せる）
        Mood pose = now == Mood.Blink ? Mood.Wait : now;
        if (pose != posed && now != Mood.Blink) popStart = Time.time;
        if (now != Mood.Blink) posed = pose;

        float breath = Mathf.Sin(Time.time * 2.6f + phase) * 0.014f, up = 0f, wide = 0f;
        if (now == Mood.Eat) wide = Mathf.Sin(Time.time * 26f) * 0.030f;
        if (now == Mood.Want) breath *= 1.8f;
        float pop = (Time.time - popStart) / 0.4f;
        if (pop < 1f) wide += Mathf.Sin(pop * Mathf.PI * 3f) * Mathf.Exp(-pop * 3f) * 0.12f;
        float hop = (Time.time - hopStart) / HopTime;
        if (hop < Hops)
        {
            float k = Mathf.Sin(hop % 1f * Mathf.PI) * (hop < 1f ? 1f : 0.55f);
            up = k * 0.17f;
            wide += (0.35f - k) * 0.10f; // 着地でつぶれ、空中でのびる
        }
        wide += Rub * (0.035f + Mathf.Sin(Time.time * 9f) * 0.014f);
        var rt = art.rectTransform;
        rt.localRotation = Quaternion.Euler(0f, 0f, -7f * Lean);
        rt.anchoredPosition = home + Vector2.up * (up * rt.rect.height);
        rt.localScale = new Vector3(1f - breath + wide, 1f + breath - wide, 1f);
    }

    private void Draw(Mood m)
    {
        art.texture = coats[coat % coats.Length];
        int i = (int)m;
        art.uvRect = new Rect(i % 3 / 3f, i < 3 ? 0.5f : 0f, 1f / 3f, 0.5f);
    }
}
