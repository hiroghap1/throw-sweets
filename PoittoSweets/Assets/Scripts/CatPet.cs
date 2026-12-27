using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 大きな猫がいる画面で、猫をなでると喜ぶ。指のほうへ頭をかたむけ、ごろごろのどを鳴らし、ハートが飛ぶ。たっぷりなでると、とびはねて鳴く。
/// ぽんっと触っただけでも、にこっとする。猫がボタンの上にいるとき（相方選び）は、押せばボタン、なでれば猫が受ける。
/// </summary>
[RequireComponent(typeof(CatView))]
public class CatPet : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    private const float HeartEvery = 120f; // 何目盛りなでるごとに、ハートが 1 つ飛ぶか
    private const int JoyEvery = 7;        // ハート何個ごとに、とびはねるか

    /// <summary>飛んだハートと、とびはねた回数（自動テスト用）</summary>
    public static int HeartCount, JoyCount;

    private CatView cat;
    private RectTransform body;
    private float stroke, petUntil = -1f, lean, wantLean;
    private int hearts;
    private bool stroked;

    private void Awake()
    {
        cat = GetComponent<CatView>();
        body = cat.art.rectTransform;
    }

    public void OnPointerDown(PointerEventData e) => stroked = false;

    public void OnDrag(PointerEventData e)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(body, e.position, e.pressEventCamera, out Vector2 at)) return;
        Rect r = body.rect;
        if (at.x < r.xMin || at.x > r.xMax || at.y < r.yMin || at.y > r.yMax) return; // 猫の外では、なでたことにしない
        RectTransformUtility.ScreenPointToLocalPointInRectangle(body, e.position - e.delta, e.pressEventCamera, out Vector2 before);
        float move = Mathf.Min((at - before).magnitude, 80f);
        if (move <= 0f) return;
        stroked = true;
        e.eligibleForClick = false; // 指を離しても、下のボタンを押したことにしない
        petUntil = Time.time + 0.4f;
        wantLean = Mathf.Clamp((at.x - r.center.x) / (r.width * 0.4f), -1f, 1f);
        stroke += move;
        if (stroke < HeartEvery) return;
        stroke = 0f;
        hearts++;
        Love(at, 1);
        Haptics.Impact(0.08f);
        if (hearts % JoyEvery != 0) return;
        JoyCount++;
        cat.Hop();
        SoundPlayer.Meow();
        Love(new Vector2(r.center.x, r.yMin + r.height * 0.75f), 6);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (stroked || e.dragging || ExecuteEvents.GetEventHandler<IPointerClickHandler>(gameObject) != null) return;
        // 触っただけ
        cat.Show(CatView.Mood.Happy, 0.9f);
        cat.Hop();
        SoundPlayer.Meow();
        Rect r = body.rect;
        Love(new Vector2(r.center.x, r.yMin + r.height * 0.75f), 2);
    }

    private void Love(Vector2 at, int count)
    {
        HeartCount += count;
        var fx = UiFx.Instance;
        if (fx != null) fx.Love(fx.back.InverseTransformPoint(body.TransformPoint(at)), count, Mathf.Clamp(body.rect.width * 0.2f, 44f, 76f));
    }

    private void Update()
    {
        bool petting = Time.time < petUntil;
        if (petting)
        {
            cat.Show(CatView.Mood.Happy, 0.25f);
            SoundPlayer.Purr();
        }
        lean = Mathf.Lerp(lean, petting ? wantLean : 0f, 1f - Mathf.Exp(-Time.deltaTime * 9f));
        cat.Lean = lean;
        cat.Rub = Mathf.MoveTowards(cat.Rub, petting ? 1f : 0f, Time.deltaTime * 5f);
    }

    private void OnDisable()
    {
        petUntil = -1f;
        cat.Lean = cat.Rub = lean = 0f;
    }
}
