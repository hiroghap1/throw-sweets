using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>押すとむにっとつぶれ、離すと音が鳴ってぷるんと戻るボタン。ポーズ中も動く</summary>
public class Squish : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public UiSound.Kind sound = UiSound.Kind.Tap;

    private float amount, speed; // 0 = ふつう、1 = つぶれている
    private bool pressed;

    public void OnPointerDown(PointerEventData _) => pressed = true;
    public void OnPointerUp(PointerEventData _) => pressed = false;
    // Button の処理のあとに呼ばれる。「効果音」を入れたときはこの音が鳴り、切ったときは鳴らない
    public void OnPointerClick(PointerEventData _) => UiSound.Play(sound);

    private void OnDisable()
    {
        pressed = false;
        amount = speed = 0f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (!pressed && amount == 0f && speed == 0f) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.02f);
        speed += (((pressed ? 1f : 0f) - amount) * 900f - speed * 22f) * dt; // ばね。少し行き過ぎて戻る
        amount += speed * dt;
        if (!pressed && Mathf.Abs(amount) < 0.004f && Mathf.Abs(speed) < 0.05f) amount = speed = 0f;
        transform.localScale = new Vector3(1f + amount * 0.03f, 1f - amount * 0.10f, 1f);
    }
}
