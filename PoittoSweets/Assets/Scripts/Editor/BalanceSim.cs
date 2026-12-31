using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 遊びのバランスを測る。ボットに何ゲームも遊ばせ、投げた数・得点・到達ティア・カウンターの埋まり方と、
/// 「ラインを越えたお菓子があるのに続いた時間」を記録する。
///   Unity -batchmode -executeMethod BalanceSim.Run -sim "名前:奥への傾き(度):摩擦:大きさの倍率:奥の壁のz;..." -simGames 4 （-quit は付けない）
/// -simStages を付けると、代わりに各ステージを -simGames 回ずつ遊び、クリアまでに投げた数を出す（投げる数の上限と星の基準を決めるため、上限は外して測る）。
/// -simOnly 6,7 で、測るステージを選べる。お菓子の順番は回ごとに決まっているので、測り足すときは -simFrom 16 のように、始める番号をずらす。
/// さらに -simSwap 3 を付けると、狙うボットが NEXT との入れ替えを 3 回まで使う。
/// -simBag 4,4,5 で、手元に出る組み合わせを変えて試せる。
/// -simAim を付けると、狙うボットだけで測る（時間が半分になる）。
/// -simKinds 0,1,2 で、遊ぶボットを選ぶ（0 = でたらめ、1 = 目の前の合成だけねらう、2 = 上手: 投げた先まで読む ShotOracle。無料のいれかえも使う）。
/// 1 回ごとの投げた数は「[Raw]」の行に出る（-1 = ラインを越えて終わり）。投げる数や星の基準は、これをもとに決める。
/// -simDaily を付けると、日替わりの「今日のおやつ」28 日ぶん（-simOnly 1〜28）を、-simStages と同じように測る。
/// 29〜35 はバレンタインの週（2027 年 2 月 8 日〜）、36 は猫の日。
/// どの測り方でも、チョコのお菓子ができた数を「[Choco]」の行に出す（チョコの箱の量を決めるため）。
/// -simPartner を付けると、パートナーモードを猫ごとに -simGames 回ずつ遊ぶ（-simSkill 0,0.5,1 = ねらって投げる割合、-simOnly 0,1 = 猫）。
/// -simTimed を付けると、タイムアタックを -simGames 回ずつ遊び、3 分の得点を出す（メダルの点を決めるため）。
/// -simWait 1.2,0.7 = お菓子が手元に出てから投げるまでの秒数、-simInterval 1.5 = 投げる間隔の下限、-simSkill 0.5,1 = ねらって投げる割合、-simKinds 1,2 = ボット。
/// 傾き・摩擦を負の値にする（大きさと壁は省く）と、いまのゲームの設定のまま測る。
/// </summary>
public static class BalanceSim
{
    private static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    private static bool HasPartner => Array.IndexOf(Environment.GetCommandLineArgs(), "-simPartner") >= 0;
    private static bool HasTimed => Array.IndexOf(Environment.GetCommandLineArgs(), "-simTimed") >= 0;
    private static bool HasDaily => Array.IndexOf(Environment.GetCommandLineArgs(), "-simDaily") >= 0;
    private static bool HasStages => HasDaily || Array.IndexOf(Environment.GetCommandLineArgs(), "-simStages") >= 0;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!Application.isBatchMode || (Arg("-sim") == null && !HasStages && !HasPartner && !HasTimed)) return;
        StageFlow.Current = StageFlow.Endless;
        UnityEngine.Object.DontDestroyOnLoad(new GameObject("__BalanceSim").AddComponent<Runner>());
    }

    private class Runner : MonoBehaviour
    {
        private static readonly int MaxThrows = int.Parse(Arg("-simThrows") ?? "600");
        private (SweetData, float)[] tiersBase;

        // ぶつかったあとの思いがけない動き。実際に動いた距離から測る（同じお菓子は 0.5 秒に 1 回まで数える）
        private readonly Dictionary<SweetController, (Vector3 pos, bool touched, float last)> track = new();
        private readonly int[] odd = new int[3]; // 跳ね上がり / 手前へ / 横
        private readonly float[] peak = new float[3];
        private int oddThrows;
        private readonly List<int> partyAt = new();

        private int tick;

        private void FixedUpdate()
        {
            if (++tick % 5 != 0) return; // 0.1 秒ごと。目に見えない 1 コマだけの揺れは数えない
            var all = SweetController.All;
            foreach (var s in all)
            {
                if (!s.Launched) continue;
                Vector3 p = s.transform.position;
                if (!track.TryGetValue(s, out var t)) { track[s] = (p, false, -9f); continue; }
                Vector3 v = (p - t.pos) / (5f * Time.fixedDeltaTime);
                if (t.touched)
                {
                    float[] a = { v.y, -v.z, Mathf.Abs(v.x) }, limit = { 1.5f, 1.5f, 3f };
                    bool hit = false;
                    for (int i = 0; i < 3; i++)
                    {
                        peak[i] = Mathf.Max(peak[i], a[i]);
                        if (a[i] > limit[i] && Time.time - t.last > 0.5f) { odd[i]++; hit = true; }
                    }
                    if (hit) t.last = Time.time;
                }
                foreach (var o in all)
                    if (o != s && o.Launched && (o.transform.position - p).magnitude < o.data.radius + s.data.radius + 0.03f) t.touched = true;
                track[s] = (p, t.touched, t.last);
            }
            foreach (var gone in track.Keys.Where(k => k == null).ToArray()) track.Remove(gone);
        }

        private IEnumerator Start()
        {
            Time.captureDeltaTime = 1f / 60f;
            int games = int.Parse(Arg("-simGames") ?? "4");
            if (HasPartner || HasStages || HasTimed)
            {
                yield return HasTimed ? RunTimed(games) : HasPartner ? RunPartner(games) : RunStages(games);
                EditorApplication.Exit(0);
                yield break;
            }
            foreach (string v in Arg("-sim").Split(';'))
            {
                string[] p = v.Split(':');
                float tilt = float.Parse(p[1], CultureInfo.InvariantCulture), friction = float.Parse(p[2], CultureInfo.InvariantCulture);
                float size = p.Length > 3 ? float.Parse(p[3], CultureInfo.InvariantCulture) : 1f, wall = p.Length > 4 ? float.Parse(p[4], CultureInfo.InvariantCulture) : 8.15f;
                if (tiersBase == null) tiersBase = MergeSystem.Instance.tiers.Select(t => (t, t.radius)).ToArray();
                Resize(size);
                foreach (bool smart in new[] { false, true })
                {
                    if (!smart && Array.IndexOf(Environment.GetCommandLineArgs(), "-simAim") >= 0) continue; // 狙うボットだけ
                    var rows = new List<float[]>();
                    var parties = new List<string>();
                    Array.Clear(MergeSystem.Made, 0, MergeSystem.Made.Length);
                    thrownAll = 0;
                    Array.Clear(odd, 0, 3); Array.Clear(peak, 0, 3); oddThrows = 0;
                    for (int g = 0; g < games; g++)
                    {
                        UnityEngine.Random.InitState(100 + g);
                        SceneManager.LoadScene(0);
                        yield return null;
                        yield return null;
                        Physics.gravity = tilt >= 0f ? Quaternion.Euler(-tilt, 0f, 0f) * Vector3.down * 9.81f : InputHandler.Gravity;
                        GameObject.Find("WallBack").transform.position = new Vector3(0f, 1.5f, wall);
                        MergeSystem.Finales = 0;
                        partyAt.Clear();
                        yield return Game(smart, friction, rows);
                        parties.Add(partyAt.Count == 0 ? "-" : string.Join("/", partyAt)); // 何投目でパーティーになったか
                    }
                    Choco($"エンドレス {(smart ? "狙う" : "適当")}");
                    float Avg(int i) => rows.Average(r => r[i]);
                    Debug.Log($"[Sim] {p[0]} {(smart ? "狙う" : "適当")}: 投げ={Avg(0):0} ({string.Join(",", rows.Select(r => r[0]))}) 得点={Avg(1):0} 最大ティア={string.Join(",", rows.Select(r => r[2]))} パーティー={string.Join(",", parties)} " +
                              $"終了時の個数={Avg(3):0} 埋まり[手前/中/奥]={Avg(4):0}/{Avg(5):0}/{Avg(6):0}% 越えたのに続いた回数={Avg(7):0.0} 最長={rows.Max(r => r[8]):0.0}秒 終了までの越え時間={Avg(9):0.0}秒");
                    Debug.Log($"[Sim] {p[0]} 思いがけない動き（100 投あたり / 最大の速さ m/s）: 跳ね上がり={100f * odd[0] / oddThrows:0.0}/{peak[0]:0.0} 手前へ={100f * odd[1] / oddThrows:0.0}/{peak[1]:0.0} 横={100f * odd[2] / oddThrows:0.0}/{peak[2]:0.0}");
                }
            }
            Resize(1f); // Prefab への変更は終了時に保存されてしまうため、必ず元へ戻す
            EditorApplication.Exit(0);
        }

        private float pace = 0.6f; // 手元に出てから投げるまでの秒数
        private float skill = 1f; // ねらって投げる割合（残りは、でたらめ）

        private IEnumerator RunPartner(int games)
        {
            if (Arg("-simTune") is { } tune) PartnerMode.Tune = tune.Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            foreach (int cat in (Arg("-simOnly") ?? "0,1,2").Split(',').Select(int.Parse))
                foreach (float s in (Arg("-simSkill") ?? "0,0.5,1").Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)))
                {
                    skill = s;
                    var served = new List<int>();
                    var throws = new List<int>();
                    var log = new List<(int tier, int given, int used, bool ok, int nth)>();
                    int line = 0;
                    MergeSystem.Finales = 0;
                    Array.Clear(MergeSystem.Made, 0, MergeSystem.Made.Length);
                    thrownAll = 0;
                    for (int g = 0; g < games; g++)
                    {
                        UnityEngine.Random.InitState(900 + g);
                        PartnerMode.Cat = cat;
                        StageFlow.Current = StageFlow.Partner;
                        SceneManager.LoadScene(0);
                        yield return null;
                        yield return null;
                        yield return Game(true, -1f, new List<float[]>());
                        var mode = PartnerMode.Instance;
                        served.Add(mode.Served);
                        throws.Add(StageFlow.Instance.Used);
                        if (mode.Hearts > 0) line++;
                        log.AddRange(mode.Log.Select((l, i) => (l.tier, l.given, l.used, l.ok, i)));
                    }
                    string Rate(IEnumerable<(int tier, int given, int used, bool ok, int nth)> rows)
                    {
                        var r = rows.ToArray();
                        return r.Length == 0 ? "-" : $"{100f * r.Count(x => x.ok) / r.Length:0}%({r.Average(x => x.given):0}投中{(r.Any(x => x.ok) ? r.Where(x => x.ok).Average(x => x.used) : 0):0})";
                    }
                    Choco($"おねだり {Stages.CatNames[cat]} {skill:0.0}");
                    Debug.Log($"[Sim] おねだり {Arg("-simTune")} {Stages.CatNames[cat]} ねらう割合={skill:0.0}: 届けた数 平均={served.Average():0.0} ({string.Join(",", served)}) 投げ={throws.Average():0} ライン越えで終わり={line}/{games} パーティー={MergeSystem.Finales} " +
                              $"間に合った割合 1〜5つめ={Rate(log.Where(l => l.nth < 5))} 6〜10={Rate(log.Where(l => l.nth is >= 5 and < 10))} 11〜20={Rate(log.Where(l => l.nth is >= 10 and < 20))} 21〜={Rate(log.Where(l => l.nth >= 20))} / " +
                              string.Join(" ", Enumerable.Range(3, 7).Select(t => $"T{t}={Rate(log.Where(l => l.tier == t))}")));
                }
        }

        // タイムアタックの得点。人の速さに近づけるため、投げるまでの秒数を変えて測る
        private IEnumerator RunTimed(int games)
        {
            static float[] Numbers(string name, string fallback) => (Arg(name) ?? fallback).Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            foreach (float kind in Numbers("-simKinds", "1,2"))
                foreach (float s in kind == 2 ? new[] { 1f } : Numbers("-simSkill", "0.5,1"))
                    foreach (float w in Numbers("-simWait", "1.4,0.8"))
                    {
                        expert = kind == 2;
                        skill = s;
                        pace = w;
                        var scores = new List<int>();
                        var throws = new List<int>();
                        int line = 0, parties = 0;
                        for (int g = 0; g < games; g++)
                        {
                            UnityEngine.Random.InitState(1300 + g + int.Parse(Arg("-simFrom") ?? "0"));
                            StageFlow.Current = StageFlow.Timed;
                            SceneManager.LoadScene(0);
                            yield return null;
                            yield return null;
                            if (Arg("-simInterval") is { } interval) FindFirstObjectByType<SweetSpawner>().throwInterval = float.Parse(interval, CultureInfo.InvariantCulture);
                            yield return Game(true, -1f, new List<float[]>());
                            scores.Add(GameManager.Instance.Score);
                            throws.Add(StageFlow.Instance.Used);
                            parties += MergeSystem.Instance.Parties;
                            if (!TimeAttack.Instance.Closed) line++;
                        }
                        Debug.Log($"[Raw] timed {kind} {s} {w} {string.Join(",", scores)}");
                        scores.Sort();
                        Debug.Log($"[Sim] タイムアタック {KindNames[(int)kind]} ねらう割合={s:0.0} 待ち={w:0.0}秒: 得点 最低={scores[0]} 25%={scores[games / 4]} 中央={scores[games / 2]} 75%={scores[games * 3 / 4]} 最高={scores[^1]} 投げ={throws.Average():0} ライン越え={line}/{games} パーティー={parties}");
                    }
        }

        private IEnumerator RunStages(int games)
        {
            Stages.Stage[] list = HasDaily ? DailyMenu.All.Concat(DailyMenu.Special).ToArray() : Stages.All;
            for (int s = 1; s <= list.Length; s++)
            {
                if (Arg("-simOnly") is { } only && !only.Split(',').Contains(s.ToString())) continue;
                var stage = list[s - 1];
                int limit = stage.throws;
                if (Arg("-simBag") is { } bag) stage.bag = bag.Split(',').Select(int.Parse).ToArray();
                stage.throws = 400;
                foreach (int kind in (Arg("-simKinds") ?? (Array.IndexOf(Environment.GetCommandLineArgs(), "-simAim") >= 0 ? "1" : "0,1")).Split(',').Select(int.Parse))
                {
                    bool smart = kind > 0;
                    expert = kind == 2;
                    var raw = new List<int>();
                    var used = new List<int>();
                    int failed = 0, boxesLeft = 0;
                    Array.Clear(MergeSystem.Made, 0, MergeSystem.Made.Length);
                    thrownAll = 0;
                    for (int g = 0; g < games; g++)
                    {
                        UnityEngine.Random.InitState(500 + g + int.Parse(Arg("-simFrom") ?? "0"));
                        StageFlow.Current = HasDaily ? StageFlow.Daily : s;
                        DailyMenu.Forced = s <= DailyMenu.All.Length ? s - 1 : s < DailyMenu.All.Length + DailyMenu.Special.Length ? DailyMenu.WeekFirst + s - 1 - DailyMenu.All.Length : DailyMenu.CatDay;
                        DailyMenu.Begin();
                        SceneManager.LoadScene(0);
                        yield return null;
                        yield return null;
                        if (Arg("-simSwap") is { } n) FindFirstObjectByType<SweetSpawner>().swaps = int.Parse(n);
                        yield return Game(smart, -1f, new List<float[]>());
                        boxesLeft += GiftBox.Boxes.Count;
                        if (GameManager.Instance.Cleared) used.Add(StageFlow.Instance.Used); else failed++;
                        raw.Add(GameManager.Instance.Cleared ? StageFlow.Instance.Used : -1);
                    }
                    Debug.Log($"[Raw] {s} {kind} {string.Join(",", raw)}");
                    Choco($"{(HasDaily ? "日替わり" : "ステージ")}{s} {KindNames[kind]}");
                    used.Sort();
                    int At(float q) => used.Count == 0 ? -1 : used[Mathf.Min(used.Count - 1, (int)(q * used.Count))];
                    Debug.Log($"[Sim] ステージ{s} {KindNames[kind]}: クリアまで 最少={At(0f)} 25%={At(0.25f)} 中央={At(0.5f)} 75%={At(0.75f)} 90%={At(0.9f)} 最多={At(1f)} ライン越え={failed}/{games} 開けずに残った箱={(float)boxesLeft / games:0.0} " +
                              $"上限{limit}投なら成功={100f * used.Count(u => u <= limit) / games:0}% 星3={100f * used.Count(u => u <= stage.star3) / games:0}% 星2以上={100f * used.Count(u => u <= stage.star2) / games:0}%");
                }
            }
        }

        private int thrownAll;

        // 100 投あたり、チョコのお菓子がいくつできて、ハートのチョコがいくつたまるか
        private void Choco(string name)
        {
            float per = 100f / Mathf.Max(1, thrownAll);
            Debug.Log($"[Choco] {name}: 投げ={thrownAll} 100投あたり {string.Join(" ", Valentine.Tiers.Select(t => $"T{t}={MergeSystem.Made[t] * per:0.0}"))} ハート={Valentine.Tiers.Sum(t => MergeSystem.Made[t] * Valentine.Worth(t)) * per:0.0}");
        }

        private static readonly string[] KindNames = { "適当", "狙う", "上手" };
        private static bool expert;

        private void Resize(float size)
        {
            foreach (var (t, radius) in tiersBase)
            {
                t.radius = radius * size;
                t.prefab.transform.localScale = Vector3.one * (t.radius * 2f);
            }
        }

        private IEnumerator Game(bool smart, float friction, List<float[]> rows)
        {
            var gm = GameManager.Instance;
            var input = FindFirstObjectByType<InputHandler>();
            var since = new Dictionary<SweetController, float>();
            int thrown = 0, missed = 0;
            float longest = 0f, wait = 0f, final = 0f;
            var material = new PhysicsMaterial { bounciness = 0.3f, dynamicFriction = friction, staticFriction = friction, bounceCombine = PhysicsMaterialCombine.Average };
            while (!gm.IsGameOver && thrown < MaxThrows)
            {
                yield return null;
                if (friction >= 0f) foreach (var s in SweetController.All) s.GetComponent<Collider>().sharedMaterial = material;

                // 見た目でラインの手前にかかっているお菓子（投げた直後の 1 秒は除く）
                foreach (var s in SweetController.All)
                {
                    bool over = s.Launched && s.TimeSinceLaunch > 1f && s.transform.position.z - s.data.radius < gm.lineZ;
                    if (over) { if (!since.ContainsKey(s)) since[s] = Time.time; }
                    else if (since.TryGetValue(s, out float t0)) { Close(t0); since.Remove(s); }
                }
                foreach (var gone in since.Keys.Where(k => k == null).ToArray()) { Close(since[gone]); since.Remove(gone); }

                if (input.spawner.Current == null) { wait = 0f; continue; }
                wait += Time.deltaTime;
                if (wait < pace || !input.spawner.Ready) continue;
                if (expert) ShotOracle.Aim(input);
                else if (smart && (skill >= 1f || UnityEngine.Random.value < skill)) Aim(input); else input.SetAim(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.value);
                input.PlaceLauncher();
                input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
                thrown++;
                thrownAll++;
                oddThrows++;
                while (partyAt.Count < MergeSystem.Finales) partyAt.Add(thrown);
            }
            if (since.Count > 0) final = Time.time - since.Values.Min();
            var all = SweetController.All.Where(s => s.Launched).ToArray();
            rows.Add(new[] { thrown, gm.Score, all.Length == 0 ? 0 : all.Max(s => s.data.tier), all.Length,
                Fill(all, -1.8f, 1.4f), Fill(all, 1.4f, 4.7f), Fill(all, 4.7f, 8f), missed, longest, final });

            void Close(float t0)
            {
                float d = Time.time - t0;
                if (d > 1.5f) missed++;
                longest = Mathf.Max(longest, d);
            }
        }

        // カウンターを真上から見て、お菓子に覆われている割合
        private static float Fill(SweetController[] all, float z0, float z1)
        {
            int hit = 0, n = 0;
            for (float z = z0; z < z1; z += 0.1f)
                for (float x = -2.4f; x < 2.4f; x += 0.1f)
                {
                    if (Mathf.Abs(x) > Mathf.Lerp(1.36f, 2.45f, Mathf.InverseLerp(-2.7f, 2.3f, z))) continue;
                    n++;
                    foreach (var s in all)
                    {
                        Vector3 p = s.transform.position;
                        if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < s.data.radius * s.data.radius) { hit++; break; }
                    }
                }
            return 100f * hit / n;
        }

        // 投げ方を総当たりし、最初に触れるのが同じお菓子になるものを選ぶ。無ければ、できるだけ奥で止まるもの
        private static void Aim(InputHandler input)
        {
            var held = input.spawner.Current;
            var plan = Plan(input, held.data);
            if (plan.score < 100f && input.spawner.CanSwap && (Arg("-simSwap") != null || HasPartner))
            {
                var other = Plan(input, input.spawner.NextData);
                if (other.score >= 100f)
                {
                    input.spawner.Swap();
                    plan = other;
                }
            }
            input.SetAim(plan.aim, plan.lift);
        }

        private static (float score, float aim, float lift) Plan(InputHandler input, SweetData data)
        {
            float r = data.radius;
            (float score, float aim, float lift) best = (float.MinValue, 0f, 0f);
            var others = SweetController.All.Where(s => s.Launched).ToArray();
            for (int a = -10; a <= 10; a++)
                foreach (float lift in new[] { 0f, 0.25f, 0.4f, 0.55f, 0.7f, 0.85f, 1f })
                {
                    input.SetAim(a / 10f, lift);
                    Vector3 p = input.transform.position + Vector3.up * r, v = input.ThrowVelocity(r);
                    p.x = input.Aim * (input.launchHalfWidth - r);
                    bool air = v.y > 0f;
                    float score = 0f;
                    for (int i = 0; i < 200; i++)
                    {
                        if (air) v += Physics.gravity * 0.03f;
                        else { float sp = v.magnitude - InputHandler.SlideDeceleration * 0.03f; if (sp <= 0f) break; v = v.normalized * sp; }
                        p += v * 0.03f;
                        if (air && v.y < 0f && p.y < InputHandler.SurfaceY(p.z) + r) { air = false; v.y = 0f; v *= 0.7f; }
                        if (Obstacle.All.FirstOrDefault(o => ((o is ToyMouse m ? m.At((i + 1) * 0.03f) : o.transform.position) - p).magnitude < o.Radius + r) is { } block) // 仕掛けに当たって止まる
                        {
                            if (block is Pudding) score = 12f; // 合わせる相手がいなければ、奥に置くより先にプリンをどかす
                            else if (block is ToyMouse) score = -4f;
                            break;
                        }
                        var hit = others.FirstOrDefault(o => (o.transform.position - p).sqrMagnitude < Mathf.Pow(o.data.radius + r, 2f));
                        if (hit == null) continue;
                        if (data.tier == 0) score = 60f + hit.data.tier * 5f; // にじいろは、大きいものに
                        else if (hit.data.tier == data.tier) score = GiftBox.Boxes.Any(b => GiftBox.IsNear(hit.transform.position, r * 1.25f, b)) ? 120f : 100f; // 箱が開く合成を優先
                        break;
                    }
                    score += p.z + UnityEngine.Random.value * 0.5f;
                    if (score > best.score) best = (score, a / 10f, lift);
                }
            return best;
        }
    }
}
