using System.Collections;
using UnityEngine;

public class SweetSpawner : MonoBehaviour
{
    [Tooltip("ティア昇順（1〜11）")]
    public SweetData[] tiers;
    public float respawnDelay = 0.9f;

    public SweetController Current { get; private set; }
    public SweetData NextData { get; private set; }

    private int nextVariant; // NEXT に見せた色ちがいを、そのまま次に出す

    private void Start()
    {
        PickNext();
        SpawnHeld();
    }

    private void Update()
    {
        // 保持中のスイーツは発射位置に追従（カウンター面に接するよう半径分持ち上げる）
        if (Current != null) Current.transform.position = transform.position + Vector3.up * Current.data.radius;
    }

    private void PickNext()
    {
        NextData = PickWeighted();
        nextVariant = Random.Range(0, 1000); // SweetFace 側で色数の余りを取る
    }

    private SweetData PickWeighted()
    {
        int max = StageFlow.Instance != null ? StageFlow.Instance.MaxDrop : int.MaxValue;
        float total = 0f;
        foreach (var t in tiers) if (t.tier <= max) total += t.dropWeight;
        float r = Random.value * total;
        foreach (var t in tiers)
        {
            if (t.tier > max) break;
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

        GameObject go = Instantiate(data.prefab, transform.position + Vector3.up * data.radius, Quaternion.identity);
        go.GetComponent<Rigidbody>().isKinematic = true;
        Current = go.GetComponent<SweetController>();
        var face = go.GetComponentInChildren<SweetFace>();
        if (face != null) face.SetVariant(variant);

        GameManager.Instance.ShowNext(flow != null && flow.ThrowsLeft <= 1 ? null : NextData, nextVariant); // 最後の 1 投なら次は無い
    }

    public void Throw(Vector3 velocity)
    {
        if (Current == null) return;

        var rb = Current.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.linearVelocity = velocity;
        Current.OnLaunched();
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
