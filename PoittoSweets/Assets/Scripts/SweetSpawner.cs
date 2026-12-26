using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SweetSpawner : MonoBehaviour
{
    [Tooltip("ティア昇順（1〜11）")]
    public SweetData[] tiers;
    public float respawnDelay = 0.9f;

    public SweetController Current { get; private set; }
    public SweetData NextData { get; private set; }

    [Header("入れ替え（NEXT をタップ）")]
    [Tooltip("1 ゲームごとに無料で使える回数。使い切ったら、アイテムの「いれかえ」を使う")]
    public int swaps = 3;
    public RectTransform nextCard;
    public Image swapBadge;
    public Sprite swapOn, swapOff;
    public TextMeshProUGUI swapText;

    private int nextVariant; // NEXT に見せた色ちがいを、そのまま次に出す
    private int heldVariant;

    /// <summary>最後の 1 投では次のお菓子が無いので、入れ替えられない</summary>
    public bool CanSwap => SwapsLeft > 0 && Current != null && !PauseMenu.IsPaused && !GameManager.Instance.IsGameOver && HasNext;
    private int SwapsLeft => swaps + Items.Count(Items.Kind.Swap);
    private static bool HasNext => StageFlow.Instance == null || StageFlow.Instance.ThrowsLeft > 1;

    private readonly List<int> bag = new(); // ステージで、まだ出していないお菓子

    private void Start()
    {
        PickNext();
        ShowSwaps();
        Begin();
    }

    /// <summary>最初の 1 つを出す（ステージの説明を閉じたときにも呼ばれる）</summary>
    public void Begin()
    {
        if (Current == null) SpawnHeld();
    }

    private void Update()
    {
        // 保持中のスイーツは発射位置に追従（カウンター面に接するよう半径分持ち上げる）
        if (Current != null) Current.transform.position = transform.position + Vector3.up * Current.data.radius;
    }

    private void PickNext()
    {
        NextData = StageFlow.Stage != null ? PickFromBag(StageFlow.Stage.bag) : PickWeighted();
        nextVariant = Random.Range(0, 1000); // SweetFace 側で色数の余りを取る
    }

    private SweetData PickFromBag(int[] full)
    {
        if (bag.Count == 0) bag.AddRange(full);
        int i = Random.Range(0, bag.Count);
        int tier = bag[i];
        bag.RemoveAt(i);
        return tiers[tier - 1];
    }

    private SweetData PickWeighted()
    {
        float total = 0f;
        foreach (var t in tiers) total += t.dropWeight;
        float r = Random.value * total;
        foreach (var t in tiers)
        {
            r -= t.dropWeight;
            if (r <= 0f) return t;
        }
        return tiers[0];
    }

    private void SpawnHeld()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver) return;
        var flow = StageFlow.Instance;
        if (flow != null && !flow.CanSpawn) return;

        SweetData data = NextData;
        int variant = nextVariant;
        PickNext();
        Hold(data, variant);
    }

    /// <summary>手元のお菓子と NEXT を入れ替える。投げる数は減らない</summary>
    public void Swap()
    {
        if (!CanSwap)
        {
            UiSound.Play(UiSound.Kind.Nope);
            return;
        }
        if (swaps > 0) swaps--;
        else Items.Use(Items.Kind.Swap);
        SweetData data = NextData;
        int variant = nextVariant;
        NextData = Current.data;
        nextVariant = heldVariant;
        Destroy(Current.gameObject);
        Hold(data, variant);

        Current.GetComponentInChildren<SweetFace>().Pop();
        SoundPlayer.Swap();
        var fx = UiFx.Instance;
        if (fx == null) return;
        Vector2 card = fx.FromUi(nextCard), hand = fx.FromWorld(Current.transform.position, Camera.main);
        fx.Stream(card, hand);
        fx.Stream(hand, card);
    }

    /// <summary>手元のお菓子を、アイテムに取り替える</summary>
    public void Replace(SweetData data)
    {
        Destroy(Current.gameObject);
        Hold(data, 0);
        Current.GetComponentInChildren<SweetFace>().Pop();
    }

    public void ShowSwaps()
    {
        if (swapBadge == null) return;
        swapText.text = $"×{SwapsLeft}";
        swapBadge.sprite = SwapsLeft > 0 && HasNext ? swapOn : swapOff;
    }

    private void Hold(SweetData data, int variant)
    {
        heldVariant = variant;
        GameObject go = Instantiate(data.prefab, transform.position + Vector3.up * data.radius, Quaternion.identity);
        go.GetComponent<Rigidbody>().isKinematic = true;
        Current = go.GetComponent<SweetController>();
        var face = go.GetComponentInChildren<SweetFace>();
        if (face != null) face.SetVariant(variant);

        GameManager.Instance.ShowNext(HasNext ? NextData : null, nextVariant); // 最後の 1 投なら次は無い
        ShowSwaps();
    }

    public void Throw(Vector3 velocity)
    {
        if (Current == null) return;

        var rb = Current.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.linearVelocity = velocity;
        Current.OnLaunched(true);
        SoundPlayer.Throw(Current.data.radius);
        Current = null;
        if (StageFlow.Instance != null) StageFlow.Instance.OnThrown();

        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnDelay);
        SpawnHeld();
    }
}
