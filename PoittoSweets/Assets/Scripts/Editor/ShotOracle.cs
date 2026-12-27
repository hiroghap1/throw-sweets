using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 計測用の「上手な人」。投げる前に、いまのカウンターを写した別の物理の世界で投げ方を試し、次に投げるころ（1.5 秒後）の並びがいちばん良くなるものを選ぶ。
/// 実物に合わせてあるのは、お菓子・壁・箱・プリン・ねずみの当たりと、合成・お届け・触れたあとの動きの抑え方（SweetController.Calm）。
/// 選んだあとに、指のぶれ（Shake）を足す。
/// </summary>
public static class ShotOracle
{
    /// <summary>指のぶれ。左右（-1〜1）と高さ（0〜1）それぞれの標準偏差</summary>
    public static float Shake = 0.04f;

    private const float Horizon = 1.5f, Step = 0.02f, Touch = 0.012f, Grow = 0.25f;
    private static readonly float[] Lifts = { 0f, 0.3f, 0.5f, 0.7f, 0.9f };

    private class Ball
    {
        public GameObject go;
        public Rigidbody rb;
        public SweetData data;
        public bool touched, thrown, glazed, riding;
        public float scale, from, age;
        public Vector3 pos;
    }

    private class Block
    {
        public GameObject go;
        public Obstacle source;
        public float radius;
        public int left;      // プリンの残り、箱の鍵
        public bool gone, hit;
    }

    private static Scene scene;
    private static PhysicsScene physics;
    private static readonly Dictionary<int, Stack<Ball>> pool = new();
    private static readonly List<Block> blocks = new();
    private static readonly List<(Vector3 at, Ball held)> pools = new(); // はちみつと、止めているお菓子
    private static readonly List<(SpinPlate plate, List<Ball> riders)> turns = new(); // くるくるお皿と、乗っているお菓子
    private static SweetData[] tiers;

    private static float Worth(int tier) => Mathf.Pow(2f, tier - 1) * tier;

    /// <summary>いちばん良い投げ方を選んで、ねらいに反映する。いれかえたほうが良ければ、いれかえる</summary>
    public static void Aim(InputHandler input)
    {
        Prepare();
        var spawner = input.spawner;
        var plan = Search(input, spawner.Current.data);
        if (spawner.CanSwap && spawner.NextData != spawner.Current.data)
        {
            var other = Search(input, spawner.NextData);
            if (other.value - Worth(spawner.NextData.tier) > plan.value - Worth(spawner.Current.data.tier) + 8f)
            {
                spawner.Swap();
                plan = other;
            }
        }
        input.SetAim(plan.aim + Gauss() * Shake, plan.lift + Gauss() * Shake);
    }

    private static float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(1f - UnityEngine.Random.value)) * Mathf.Cos(UnityEngine.Random.value * Mathf.PI * 2f);

    private static (float value, float aim, float lift) Search(InputHandler input, SweetData data)
    {
        (float value, float aim, float lift) best = (float.MinValue, 0f, 0f);
        void Try(float aim, float lift)
        {
            aim = Mathf.Clamp(aim, -1f, 1f);
            float v = Play(input, data, aim, lift);
            if (v > best.value) best = (v, aim, lift);
        }
        for (int a = -5; a <= 5; a++)
            foreach (float lift in Lifts) Try(a * 0.2f, lift);
        var (_, at, high) = best;
        Try(at - 0.1f, high);
        Try(at + 0.1f, high);
        return best;
    }

    // 場面が変わるたびに、壁と床を写し直す
    private static void Prepare()
    {
        if (scene.IsValid() && scene.isLoaded) return;
        pool.Clear();
        tiers = MergeSystem.Instance.tiers;
        scene = SceneManager.CreateScene("ShotOracle" + Time.frameCount, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        physics = scene.GetPhysicsScene();
        foreach (var c in UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
        {
            if (c.isTrigger || c.gameObject.scene == scene) continue;
            var go = Make(c.name);
            go.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation);
            go.transform.localScale = c.transform.lossyScale;
            var box = go.AddComponent<BoxCollider>();
            (box.center, box.size, box.sharedMaterial) = (c.center, c.size, c.sharedMaterial);
        }
    }

    private static GameObject Make(string name)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    private static Ball Take(SweetData data, Vector3 pos, Vector3 velocity, float from)
    {
        if (!pool.TryGetValue(data.tier, out var free)) pool[data.tier] = free = new Stack<Ball>();
        if (!free.TryPop(out var b))
        {
            b = new Ball { go = Make(data.name), data = data };
            var real = data.prefab.GetComponent<Rigidbody>();
            b.go.AddComponent<SphereCollider>().sharedMaterial = data.prefab.GetComponent<SphereCollider>().sharedMaterial;
            b.rb = b.go.AddComponent<Rigidbody>();
            (b.rb.mass, b.rb.linearDamping, b.rb.freezeRotation, b.rb.collisionDetectionMode) = (real.mass, real.linearDamping, true, real.collisionDetectionMode);
        }
        b.go.transform.position = pos;
        b.go.transform.localScale = Vector3.one * (data.radius * 2f * from);
        b.go.SetActive(true);
        b.rb.maxDepenetrationVelocity = 1f;
        b.rb.linearVelocity = velocity;
        (b.scale, b.from, b.age, b.touched, b.thrown, b.glazed, b.riding, b.pos) = (from, from, 0f, false, false, false, false, pos);
        return b;
    }

    private static void Drop(Ball b)
    {
        b.go.SetActive(false);
        pool[b.data.tier].Push(b);
    }

    private static float Play(InputHandler input, SweetData data, float aim, float lift)
    {
        var balls = new List<Ball>();
        foreach (var s in SweetController.All)
            if (s.Launched && !s.isMerging)
            {
                var b = Take(s.data, s.transform.position, s.GetComponent<Rigidbody>().linearVelocity, 1f);
                b.touched = true;
                b.glazed = s.glazed;
                balls.Add(b);
            }
        foreach (var o in Obstacle.All)
        {
            var go = Make(o.name);
            go.transform.position = o.transform.position;
            var col = go.AddComponent<SphereCollider>();
            col.radius = o.Radius;
            col.sharedMaterial = o.GetComponent<Collider>().sharedMaterial;
            if (o is ToyMouse) go.AddComponent<Rigidbody>().isKinematic = true;
            blocks.Add(new Block { go = go, source = o, radius = o.Radius, left = o is Pudding p ? p.Left : o is GiftBox g ? g.Locks : 0 });
        }

        pools.Clear();
        int launched = 0; // balls は、SweetController.All の飛んだものと同じ順番
        var owner = new Dictionary<SweetController, Ball>();
        foreach (var s in SweetController.All)
            if (s.Launched && !s.isMerging) owner[s] = balls[launched++];
        foreach (var h in Honey.All) pools.Add((h.transform.position, h.Held != null && owner.TryGetValue(h.Held, out var on) ? on : null));

        turns.Clear();
        foreach (var plate in SpinPlate.All)
        {
            var on = plate.Riders.Where(s => s != null && owner.ContainsKey(s)).Select(s => owner[s]).ToList();
            foreach (var b in on) b.riding = true;
            turns.Add((plate, on));
        }

        input.SetAim(aim, lift);
        Vector3 at = input.transform.position + Vector3.up * data.radius;
        at.x = input.Aim * (input.launchHalfWidth - data.radius);
        var mine = Take(data, at, input.ThrowVelocity(data.radius), 1f);
        mine.thrown = true;
        balls.Add(mine);

        var orders = StageFlow.Stage != null ? StageFlow.Instance.Missing().ToDictionary(o => o.tier, o => o.count) : new Dictionary<int, int>();
        float value = 0f;
        for (float t = 0f; t < Horizon; t += Step)
        {
            foreach (var b in balls)
            {
                b.age += Step;
                if (b.scale < 1f)
                {
                    float grown = Mathf.Lerp(b.from, 1f, Mathf.SmoothStep(0f, 1f, b.age / Grow));
                    b.rb.position += Vector3.up * ((grown - b.scale) * b.data.radius);
                    b.scale = grown;
                    b.go.transform.localScale = Vector3.one * (b.data.radius * 2f * grown);
                }
                if (!b.touched || b.riding) continue;
                Vector3 v = b.rb.linearVelocity;
                b.rb.linearVelocity = new Vector3(Mathf.Clamp(v.x * Mathf.Exp(-2.5f * Step), -2f, 2f), Mathf.Min(v.y, 0.6f), Mathf.Max(v.z, -0.8f));
            }
            foreach (var k in blocks)
                if (k.source is ToyMouse m) k.go.GetComponent<Rigidbody>().MovePosition(m.At(t));
            for (int i = 0; i < pools.Count; i++)
            {
                var (center, held) = pools[i];
                if (held != null && (!balls.Contains(held) || !Honey.Keeps(center, held.pos, held.data.tier))) held = null;
                held ??= balls.FirstOrDefault(b => !b.glazed && Honey.Catches(center, b.pos, b.data.radius * b.scale, b.data.tier));
                if (held != null) held.rb.linearVelocity = Honey.Pull(center, held.pos, held.rb.linearVelocity, Step);
                pools[i] = (center, held);
            }
            foreach (var (plate, riders) in turns)
            {
                Vector3 center = plate.transform.position;
                riders.RemoveAll(b => { bool off = !balls.Contains(b) || !SpinPlate.Keeps(center, b.pos, b.data.tier); if (off) b.riding = false; return off; });
                foreach (var b in balls)
                    if (riders.Count < SpinPlate.Seats && !b.riding && SpinPlate.Takes(center, b.pos, b.data.radius * b.scale, b.data.tier)) { b.riding = true; riders.Add(b); }
                foreach (var b in riders)
                    b.rb.linearVelocity = SpinPlate.Turn(center, plate.Way, b.pos, b.data.radius * b.scale, b.rb.linearVelocity, riders.LastOrDefault(o => o != b && o.data.tier == b.data.tier)?.pos, Step);
            }
            physics.Simulate(Step);
            foreach (var b in balls) b.pos = b.rb.position;

            foreach (var k in blocks)
            {
                if (k.gone) continue;
                Vector3 c = k.go.transform.position;
                foreach (var b in balls)
                {
                    if ((b.pos - c).magnitude > k.radius + b.data.radius * b.scale + Touch) continue;
                    b.touched = true;
                    if (k.source is ToyMouse && b.data.tier >= ToyMouse.ScaryTier) { Remove(k); break; }
                    if (b != mine || k.hit) continue;
                    k.hit = true; // 投げたものが当たった
                    if (k.source is ToyMouse) value -= 2f;
                    if (k.source is Pudding) { value += 8f; if (--k.left == 0) Remove(k); }
                    break;
                }
            }

            for (int i = 0; i < balls.Count; i++)
                for (int j = i + 1; j < balls.Count; j++)
                {
                    Ball a = balls[i], b = balls[j];
                    if ((a.pos - b.pos).magnitude > a.data.radius * a.scale + b.data.radius * b.scale + Touch) continue;
                    a.touched = b.touched = true;
                    if (a.data.tier != b.data.tier && a.data.tier != 0 && b.data.tier != 0 || a.data.tier == 0 && b.data.tier == 0) continue;
                    SweetData from = a.data.tier == 0 ? b.data : a.data;
                    if (from.tier >= tiers.Length) continue;
                    bool honey = pools.Any(p => p.held == a || p.held == b);
                    bool ordered = orders.TryGetValue(from.tier + 1, out int want) && want > 0;
                    SweetData next = tiers[honey && !ordered && from.tier <= Honey.MaxTier ? from.tier + 1 : from.tier];
                    Vector3 mid = (a.pos + b.pos) * 0.5f, v = (a.rb.linearVelocity + b.rb.linearVelocity) * 0.5f;
                    v.y = Mathf.Min(v.y, 0f);
                    if (honey) v.z = Mathf.Max(v.z, Honey.SlipSpeed);
                    if (a.riding || b.riding)
                    {
                        value += 14f; // のこりが 1 つ増える
                        if (next.tier > SpinPlate.MaxTier) v = Vector3.forward * SpinPlate.SlipSpeed;
                    }
                    Drop(a); Drop(b);
                    balls.RemoveAt(j); balls.RemoveAt(i);
                    if (orders.TryGetValue(next.tier, out int n) && n > 0)
                    {
                        orders[next.tier]--;
                        value += Worth(next.tier) * 3f + 50f;
                    }
                    else
                    {
                        Ball made = Take(next, mid, v, from.radius / next.radius);
                        made.glazed = honey;
                        balls.Add(made);
                    }
                    foreach (var k in blocks)
                    {
                        if (k.gone || k.source is not GiftBox box || k.left == 0 || (k.go.transform.position - mid).magnitude > next.radius + GiftBox.Size + 0.55f) continue;
                        value += Worth(box.Content.tier) * 0.5f;
                        if (--k.left > 0) continue;
                        Remove(k);
                        balls.Add(Take(box.Content, k.go.transform.position, Vector3.zero, Mathf.Min(1f, GiftBox.Size / box.Content.radius)));
                    }
                    i = -1; // はじめから数え直す
                    break;
                }
        }

        // 並びの良さ: 大きくまとまっているほど良い。同じものどうしが離れているほど、また、手前にあふれそうなほど悪い
        float line = GameManager.Instance.lineZ, total = balls.Sum(b => Worth(b.data.tier));
        foreach (var b in balls)
        {
            value += b.data.tier == 0 ? 20f : Worth(b.data.tier);
            float room = b.pos.z - b.data.radius - line; // 手前にあふれるまでの余裕（m）。大きなケーキの面でも、得より先に心配する
            value -= Mathf.Max(0f, 1.6f - room) * (60f + total * 0.25f);
            if (room < 0.25f) value -= total;
            float near = float.MaxValue;
            foreach (var o in balls)
            {
                if (o == b) continue;
                float gap = Mathf.Max(0f, (o.pos - b.pos).magnitude - o.data.radius - b.data.radius);
                if (o.data.tier == b.data.tier) near = Mathf.Min(near, gap);
                if (o.data.tier == b.data.tier + 1 && gap < 0.1f) value += 0.1f * Mathf.Pow(2f, b.data.tier);
            }
            if (near < float.MaxValue) value -= 0.1f * Mathf.Pow(2f, b.data.tier) * near;
        }

        foreach (var b in balls) Drop(b);
        foreach (var k in blocks) UnityEngine.Object.DestroyImmediate(k.go);
        blocks.Clear();
        return value;
    }

    private static void Remove(Block k)
    {
        k.gone = true;
        k.go.GetComponent<Collider>().enabled = false;
    }
}
