using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 自動テストプレイ。Play モードで実際に投げ、途中経過の画面と、画面外・壁抜けの有無を記録する。
///   Unity -batchmode -projectPath PoittoSweets -executeMethod Playtest.Run -playtestOut /path/dir （-quit は付けない）
///   -playtestOnly title を足すと、タイトル・あそびかた・ステージ 1 のお手本だけを確かめる（ほかに zukan / result / finale / toys / timed など）
/// </summary>
public static class Playtest
{
    private static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!Application.isBatchMode || Arg("-playtestOut") == null) return;
        StageFlow.Current = StageFlow.Endless; // 選択画面を飛ばす（ステージは CheckStages で確かめる）
        new GameObject("__Playtest").AddComponent<Runner>();
    }

    private class Runner : MonoBehaviour
    {
        private IEnumerator Start()
        {
            string dir = Arg("-playtestOut");
            // 途中で例外が出ると進まなくなるので、記録して終わる
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type != LogType.Exception) return;
                Console.WriteLine($"[Playtest] 例外で中止: {message}\n{stack}");
                EditorApplication.Exit(1);
            };
            Directory.CreateDirectory(dir);
            UnityEngine.Random.InitState(3);
            Time.captureDeltaTime = 1f / 60f;
            var input = FindFirstObjectByType<InputHandler>();
            var spawner = input.spawner;
            if (Arg("-playtestOnly") == "title")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckTitle(dir);
                yield return CheckClose(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "sets")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckSets(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "zukan")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckZukan(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "daily")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckDaily(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "choco")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckChoco(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "store")
            {
                DontDestroyOnLoad(gameObject);
                yield return ShootStore(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "encore")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckEncore(dir);
                yield return CheckHelp(dir);
                yield return CheckWords(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "help")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckHelp(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "about")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckAbout(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "review")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckReview();
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "stories")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckStories(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "shops")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckShops(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "pet")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckPet(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "partner")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckPartner(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "time")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckTime(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "result")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckResults(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "finale")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckFinale(dir);
                yield return CheckTouch(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "toys")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckPages(dir);
                yield return CheckHoney(dir);
                yield return CheckPlate(dir);
                yield return CheckToys(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "honey")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckPages(dir);
                yield return CheckHoney(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "plate")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckPages(dir);
                yield return CheckPlate(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "score")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckScore(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            if (Arg("-playtestOnly") == "timed")
            {
                DontDestroyOnLoad(gameObject);
                yield return CheckTimeAttack(dir);
                EditorApplication.Exit(0);
                yield break;
            }
            yield return CheckPause(dir);
            yield return CheckEffect(dir);
            yield return CheckThrows(dir, input, spawner);
            int merges = 0, offscreen = 0, fell = 0, thrown = 0;
            float maxZ = -99f;
            for (int i = 0; i < 24 && !GameManager.Instance.IsGameOver; i++)
            {
                while (spawner.Current == null && !GameManager.Instance.IsGameOver) yield return null;
                if (GameManager.Instance.IsGameOver) break;
                input.SetAim(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.value);
                yield return null;
                yield return null;
                if (i is 0 or 6 or 14) yield return Shot(Path.Combine(dir, $"play_{i:00}.png"), 1080, 1920);
                spawner.Throw(input.ThrowVelocity(spawner.Current.data.radius));
                thrown++;
                for (int f = 0; f < 150; f++)
                {
                    if (i == 6 && f == 25) yield return Shot(Path.Combine(dir, "play_air.png"), 1080, 1920);
                    yield return null;
                }
                foreach (var s in SweetController.All.Where(s => s.Launched))
                {
                    Vector3 pos = s.transform.position;
                    maxZ = Mathf.Max(maxZ, pos.z);
                    if (pos.y < InputHandler.SurfaceY(pos.z) - 0.1f) fell++;
                    Vector3 v = Camera.main.WorldToViewportPoint(pos);
                    if (v.x < 0f || v.x > 1f) offscreen++;
                }
                merges = Mathf.Max(merges, SweetController.All.Count == 0 ? 0 : SweetController.All.Max(s => s.data.tier));
            }
            yield return Shot(Path.Combine(dir, "play_end.png"), 1080, 1920);
            // お菓子がたまった状態で、点線がお菓子の手前に見えるか
            while (spawner.Current == null) yield return null;
            foreach (var (aim, lift, name) in new[] { (0f, 1f, "lob"), (0.5f, 0.6f, "mid"), (-0.4f, 0f, "slide") })
            {
                input.SetAim(aim, lift);
                yield return null;
                yield return null;
                yield return Shot(Path.Combine(dir, $"guide_{name}.png"), 1080, 1920);
            }
            yield return Shot(Path.Combine(dir, "play_end_iphone.png"), 1179, 2556);
            string summary = $"[Playtest] 投げた数={thrown} 残り={SweetController.All.Count} 最大ティア={merges} スコア={GameManager.Instance.Score} 画面外={offscreen} 落下={fell} 最奥z={maxZ:0.00} ゲームオーバー={GameManager.Instance.IsGameOver}";
            Debug.Log(summary);

            Debug.Log($"[Playtest] 音 投げ={SoundPlayer.ThrowCount} 着地={SoundPlayer.LandCount} ぶつかる={SoundPlayer.BumpCount} 合成={SoundPlayer.MergeCount}");

            // リトライ: シーンを読み直し、時間が動いた状態で最初から始まること
            DontDestroyOnLoad(gameObject);
            yield return Click("PauseButton");
            yield return Click("RetryButton");
            for (int i = 0; i < 10; i++) yield return null;
            Debug.Log($"[Playtest] リトライ={!PauseMenu.IsPaused && Time.timeScale == 1f && GameManager.Instance.scoreText.text == "0" && SweetController.All.Count == 1}");

            // ゲームオーバー: 発射ラインの上に置いたままにすると終わり、音が 1 回だけ鳴ること
            Vector3 over = new(0.9f, InputHandler.SurfaceY(-1.9f) + 0.3f, -1.9f);
            var stuck = Instantiate(MergeSystem.Instance.tiers[0].prefab, over, Quaternion.identity);
            stuck.GetComponent<Rigidbody>().isKinematic = true;
            stuck.GetComponent<SweetController>().OnLaunched();
            float since = Time.time, took = -1f;
            for (int i = 0; i < 300; i++)
            {
                // 途中で一瞬だけラインの奥へ押し戻されても、帳消しにならないこと
                stuck.transform.position = i is >= 100 and < 110 ? over + Vector3.forward * 3f : over;
                if (i == 120) yield return Shot(Path.Combine(dir, "danger.png"), 1080, 1920);
                yield return null;
                if (took < 0f && GameManager.Instance.IsGameOver) took = Time.time - since;
            }
            Debug.Log($"[Playtest] ラインを越えて置いてから終わるまで={took:0.0}秒");
            yield return Shot(Path.Combine(dir, "gameover.png"), 1080, 1920);
            Debug.Log($"[Playtest] ゲームオーバー={GameManager.Instance.IsGameOver} 音={SoundPlayer.GameOverCount}");
            yield return CheckStages(dir);
            yield return CheckPages(dir);
            yield return CheckHoney(dir);
            yield return CheckPlate(dir);
            yield return CheckToys(dir);
            yield return CheckScore(dir);
            yield return CheckTimeAttack(dir);
            yield return CheckFinale(dir);
            yield return CheckTouch(dir);
            yield return CheckResults(dir);
            yield return CheckTime(dir);
            yield return CheckTitle(dir);
            yield return CheckClose(dir);
            yield return CheckPartner(dir);
            yield return CheckPet(dir);
            yield return CheckDaily(dir);
            yield return CheckShops(dir);
            yield return CheckStories(dir);
            yield return CheckEncore(dir);
            yield return CheckHelp(dir);
            yield return CheckAbout(dir);
            yield return CheckChoco(dir);
            yield return CheckZukan(dir); // 記録を書きかえるので最後に
            yield return CheckSets(dir);
            yield return CheckReview();   // これも記録を書きかえる
            EditorApplication.Exit(0);
        }

        // ストアの画像（generate_store.py -- valentine）に使う場面。ふだんの全体テストでは撮らない。
        // お菓子は、その場面で本当に出るものだけを並べる
        private static IEnumerator ShootStore(string dir)
        {
            static void Place(int tier, float x, float z)
            {
                SweetData d = MergeSystem.Instance.tiers[tier - 1];
                Instantiate(d.prefab, new Vector3(x, InputHandler.SurfaceY(z) + d.radius, z), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
            }
            static void InHand(int tier) // 手元のお菓子を決める
            {
                var spawner = FindFirstObjectByType<InputHandler>().spawner;
                if (spawner.Current != null) DestroyImmediate(spawner.Current.gameObject);
                typeof(SweetSpawner).GetMethod("Hold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(spawner, new object[] { MergeSystem.Instance.tiers[tier - 1], 0 });
            }
            static void Clear()
            {
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) DestroyImmediate(s.gameObject);
            }
            for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", 3);
            Progress.Save("star_total", 9999); // プレゼントは開かない
            Progress.Save("gifts", 9999 / Items.StarsPerGift);
            Progress.Save("howto_done", 1);
            Progress.Save("shop_seen", Shops.Newest);
            for (int t = 0; t <= 11; t++) Progress.Save($"zukan_{t}", 2); // 「新しいお菓子！」の札は出さない
            int valentine = DailyMenu.WeekFirst + 6; // 2 月 14 日
            DailyMenu.Forced = valentine;
            Progress.Save("stamp_day", valentine);
            Valentine.Points = Valentine.Cells * Valentine.PerCell;
            Valentine.Shown = Valentine.Cells;
            Valentine.Seen = 2;

            // ショコラ工房で、バレンタインの注文。手元のチョコカップケーキで、奥の同じお菓子をねらう
            Shops.Current = 6;
            ShopTime.Forced = 0;
            StageFlow.Instance.PlayDaily();
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "store_menu.png"), 1080, 1920);
            yield return Click("StartButton");
            yield return Frames(20);
            Clear();
            Place(7, -.95f, 3.9f);
            Place(5, .75f, 3.5f);
            Place(3, 1.75f, 4.2f);
            Place(6, 1.6f, 5.9f);
            Place(4, -1.75f, 5.6f);
            Place(3, -1.75f, 2.5f);
            yield return Frames(120);
            InHand(5);
            yield return Frames(20);
            foreach (int aim in new[] { 10, 16, 22, 28, 34 })
            {
                FindFirstObjectByType<InputHandler>().SetAim(aim / 100f, .35f);
                yield return Frames(2);
                yield return Shot(Path.Combine(dir, $"store_play{aim}.png"), 1080, 1920);
            }

            // 夜のショコラ工房と、森のはちみつカフェ
            foreach (var (shop, time, stage, name) in new[] { (6, 2, 25, "night"), (4, 0, 34, "honey") })
            {
                Shops.Current = shop;
                ShopTime.Forced = time;
                StageFlow.Instance.Play(stage);
                yield return Frames(40);
                yield return Click("StartButton");
                yield return Frames(20);
                Clear();
                if (name == "night")
                {
                    Place(7, .95f, 3.1f);
                    Place(5, -.35f, 4.1f);
                    Place(6, -1.75f, 3.9f);
                    Place(3, -1.6f, 2.5f);
                }
                else
                {
                    Place(5, -1.35f, 2.9f);
                    Place(3, .15f, 2.3f);
                    Place(4, -.2f, 5.2f);
                }
                yield return Frames(120);
                InHand(name == "night" ? 4 : 3);
                FindFirstObjectByType<InputHandler>().SetAim(name == "night" ? -.3f : .08f, name == "night" ? .3f : .15f);
                for (int n = 0; n < 4; n++) // はち・ねずみが動くので、何枚か
                {
                    yield return Frames(30);
                    yield return Shot(Path.Combine(dir, $"store_{name}{n}.png"), 1080, 1920);
                }
            }
            Shops.Current = 0;
            ShopTime.Forced = 0;

            // 作ると、ハートのチョコが飛んでいく
            foreach (int made in new[] { 5, 7 })
            {
                Valentine.Points = 7 * Valentine.PerCell + Valentine.PerCell * 6 / 10;
                Valentine.Shown = 7;
                StageFlow.Instance.PlayDaily();
                yield return Frames(40);
                yield return Click("StartButton");
                yield return Frames(20);
                Clear();
                Place(3, -1.75f, 4.4f);
                Place(6, 1.65f, 5.4f);
                Place(4, -1.2f, 6.1f);
                yield return Frames(100);
                InHand(3);
                FindFirstObjectByType<InputHandler>().SetAim(-.45f, .35f);
                yield return Frames(20);
                yield return Pair(made - 1, .2f, 1.7f);
                for (int n = 0; n < 16; n++)
                {
                    yield return Frames(n == 0 ? 8 : 1); // 写真 1 枚で 2 コマ進む
                    yield return Shot(Path.Combine(dir, $"store_make{made}_{n:00}.png"), 1080, 1920);
                }
                yield return Frames(200);
            }

            // 箱がいっぱい → お店が開く
            Valentine.Points = Valentine.Cells * Valentine.PerCell;
            Valentine.Shown = Valentine.Cells - 1;
            Progress.Save("shop_seen_Choco", 0);
            ChocoBox.Announce = Shops.Announce = true;
            StageFlow.Instance.ToTitle();
            for (int f = 0; f < 900 && !(ChocoBox.Instance != null && ChocoBox.Instance.panel.activeSelf); f++) yield return null;
            for (int f = 0; f < 1500 && !ChocoBox.Instance.ok.activeSelf; f++) yield return null;
            for (int n = 0; n < 3; n++)
            {
                yield return Frames(24);
                yield return Shot(Path.Combine(dir, $"store_box{n}.png"), 1080, 1920);
            }
            yield return Click("ChocoOkButton");
            for (int n = 0; n < 6; n++)
            {
                yield return Frames(30);
                yield return Shot(Path.Combine(dir, $"store_open{n}.png"), 1080, 1920);
            }
        }

        // チョコの箱（バレンタイン）: お知らせ → はじまる → 遊ぶとたまる → 箱に入れる → ごほうび → いっぱいになるとお店 → 期間のあと
        private static IEnumerator CheckChoco(string dir)
        {
            const int soon = 1112; // 2027-01-17
            int first = Valentine.First, after = Valentine.Final + 1;
            static void Set(int cells, int shown, int seen)
            {
                Valentine.Points = cells * Valentine.PerCell;
                Valentine.Shown = shown;
                Valentine.Seen = seen;
            }
            static IEnumerator Title(int day, int frames)
            {
                DailyMenu.Forced = day;
                Progress.Save("stamp_day", day); // スタンプカードは出さない
                StageFlow.Instance.ToTitle();
                yield return Frames(frames);
            }
            static IEnumerator Sizes(string path)
            {
                yield return Shot(path + ".png", 1080, 1920);
                yield return Shot(path + "_iphone.png", 1179, 2556);
                yield return Shot(path + "_ipad.png", 1536, 2048);
                yield return Shot(path + "_ipad.png", 1536, 2048);
            }
            static IEnumerator Fitted(ChocoBox box) // 文字が枠に収まっているか
            {
                foreach (var t in new[] { box.note, box.left, box.count })
                {
                    t.ForceMeshUpdate();
                    if (t.isTextOverflowing || t.fontSize < 28f) Debug.LogError($"[Playtest] チョコの箱の文字がおかしい: {t.name} {t.fontSize:0} {t.text}");
                }
                yield return null;
            }
            static int N(Items.Kind k) => Items.Count(k);
            static ChocoBox Box() => ChocoBox.Instance;
            Debug.Log($"[Playtest] チョコの箱: 期間 {Valentine.First}〜{Valentine.Final}（1127〜1148）");
            Set(0, 0, 0);
            Progress.Save("shop", 0);
            Progress.Save("shop_seen", Shops.Newest);
            Progress.Save("shop_seen_Choco", 0);
            Progress.Save($"story_{Stories.Secret}", 0);
            Progress.Save("howto_done", 0);
            ChocoBox.Announce = Shops.Announce = true;

            // はじめての人・お知らせの前・お知らせ
            yield return Title(first, 200);
            Debug.Log($"[Playtest] チョコの箱: はじめての人には出さない={!Box().button.gameObject.activeSelf && !Box().panel.activeSelf}");
            Progress.Save("howto_done", 1);
            yield return Title(first - Valentine.NoticeDays - 1, 60);
            bool none = !Box().button.gameObject.activeSelf;
            yield return Title(soon, 200);
            Debug.Log($"[Playtest] チョコの箱: 前の日は出ない={none} お知らせのボタン={Box().button.gameObject.activeSelf} {Box().count.text} 印={Box().mark.activeSelf} 勝手に開かない={!Box().panel.activeSelf}");
            yield return Sizes(Path.Combine(dir, "choco_soon"));
            yield return Click("TitleChocoButton");
            yield return Frames(40);
            yield return Fitted(Box());
            yield return Shot(Path.Combine(dir, "choco_teaser.png"), 1080, 1920);
            Debug.Log($"[Playtest] チョコの箱: はじまる前のことば={Box().note.text.Replace("\n", "")}");
            Box().Collect(3, Vector3.zero);
            yield return Click("ChocoClose");
            yield return Frames(3);
            Closed("チョコの箱 → タイトル", !Box().panel.activeSelf && StageFlow.Current == StageFlow.Title && !Box().mark.activeSelf);
            Debug.Log($"[Playtest] チョコの箱: はじまる前はたまらない={Valentine.Points == 0}");

            // はじまった日: 一度だけ、自分で開く
            yield return Title(first, 0);
            for (int f = 0; f < 600 && !(Box() != null && Box().panel.activeSelf); f++) yield return null;
            yield return Frames(40);
            yield return Fitted(Box());
            yield return Sizes(Path.Combine(dir, "choco_first"));
            Debug.Log($"[Playtest] チョコの箱: はじまると自分で開く={Box().panel.activeSelf} ことば={Box().note.text.Replace("\n", "")}");
            yield return Click("Prize3");
            yield return Frames(30);
            bool locked = Box().panel.activeSelf && !StageFlow.Instance.shops.panel.activeSelf;
            yield return Click("ChocoOkButton");
            yield return Frames(300);
            Debug.Log($"[Playtest] チョコの箱: まだのごほうびは開かない={locked} もう勝手に開かない={!Box().panel.activeSelf} 札={Box().count.text}");
            yield return Shot(Path.Combine(dir, "choco_title.png"), 1080, 1920);

            // 遊ぶとたまる。1 マス分たまると、札のハートがチョコに変わる
            StageFlow.Instance.Play(5);
            yield return Frames(40);
            yield return Click("StartButton");
            yield return Frames(20);
            yield return Pair(2);
            for (int n = 0; n < 5; n++)
            {
                yield return Frames(n == 0 ? 24 : 14);
                yield return Shot(Path.Combine(dir, $"choco_fly{n}.png"), 1080, 1920);
            }
            int one = Valentine.Points;
            yield return Frames(200);
            bool gone = !Box().pill.gameObject.activeSelf;
            yield return Pair(3); // いちごカップケーキ: たまらない
            yield return Frames(80);
            bool berry = Valentine.Points == one && !Box().pill.gameObject.activeSelf;
            Valentine.Points = Valentine.PerCell - 1;
            yield return Pair(4);
            for (int n = 0; n < 5; n++)
            {
                yield return Frames(n == 0 ? 50 : 16);
                yield return Shot(Path.Combine(dir, $"choco_cell{n}.png"), 1179, 2556);
                if (Box().pill.localScale.x > 1.3f) Debug.LogError($"[Playtest] チョコの札が大きすぎる: {Box().pill.localScale.x}");
            }
            yield return Frames(260);
            Debug.Log($"[Playtest] チョコの箱: チョコシューで +{one} 札が消えた={gone} いちごではたまらない={berry} いま={Valentine.Points} 埋まる={Valentine.Filled} 札が消えた={!Box().pill.gameObject.activeSelf}");

            // ほかの遊びでも、札がじゃまにならないか。まとめてたまると、2 マス続けてでも進む
            foreach (var (mode, name) in new[] { (StageFlow.Endless, "endless"), (StageFlow.Daily, "daily"), (StageFlow.Partner, "partner"), (5, "stage") })
            {
                if (mode == StageFlow.Partner) StageFlow.Instance.PlayPartner(1); else if (mode == StageFlow.Daily) StageFlow.Instance.PlayDaily(); else StageFlow.Instance.Play(mode);
                yield return Frames(60);
                if (GameObject.Find("StartButton") != null) yield return Click("StartButton");
                yield return Frames(20);
                int had = Valentine.Points;
                Box().Collect(9, new Vector3(0f, 0.5f, 4f));
                yield return Frames(46);
                yield return Shot(Path.Combine(dir, $"choco_pill_{name}.png"), 1080, 1920);
                if (Box().pill.localScale.x > 1.3f) Debug.LogError($"[Playtest] チョコの札が大きすぎる: {Box().pill.localScale.x}");
                yield return Shot(Path.Combine(dir, $"choco_pill_{name}_ipad.png"), 1536, 2048);
                yield return Shot(Path.Combine(dir, $"choco_pill_{name}_ipad.png"), 1536, 2048);
                yield return Frames(200);
                Debug.Log($"[Playtest] チョコの箱: {name} でもたまる {had} → {Valentine.Points}");
            }
            Valentine.Points = Valentine.PerCell + 1;

            // 結果のあとに、箱へ入れる
            GameManager.Instance.End(true, Words.Clear);
            for (int f = 0; f < 1500 && !Box().panel.activeSelf; f++) yield return null;
            bool wait = !Box().ok.activeSelf;
            for (int n = 0; n < 4; n++)
            {
                yield return Frames(n == 0 ? 44 : 12);
                yield return Shot(Path.Combine(dir, $"choco_put{n}.png"), 1080, 1920);
            }
            yield return Frames(260);
            yield return Fitted(Box());
            yield return Shot(Path.Combine(dir, "choco_put_end.png"), 1080, 1920);
            Debug.Log($"[Playtest] チョコの箱: 結果のあと開いた={Box().panel.activeSelf} 入れている間は OK なし={wait} 入った数={Box().chocos.Count(c => c.gameObject.activeSelf)} ことば={Box().note.text.Replace("\n", "")} 数={Box().left.text}");
            yield return Click("ChocoOkButton");
            yield return Frames(3);
            Closed("チョコの箱 → 結果", !Box().panel.activeSelf && StageFlow.Instance.resultPanel.activeSelf);

            // 1 段そろうと、ごほうび
            int rainbow = N(Items.Kind.Rainbow), paw = N(Items.Kind.Paw);
            Valentine.Points = 3 * Valentine.PerCell;
            yield return Title(first + 2, 0);
            for (int f = 0; f < 600 && !(Box() != null && Box().panel.activeSelf); f++) yield return null;
            for (int f = 0; f < 600 && !Box().prizes[0].check.activeSelf; f++) yield return null;
            yield return Frames(14);
            yield return Shot(Path.Combine(dir, "choco_row.png"), 1080, 1920);
            yield return Fitted(Box());
            for (int f = 0; f < 600 && !Box().ok.activeSelf; f++) yield return null;
            yield return Frames(30);
            yield return Click("ChocoOkButton");
            Debug.Log($"[Playtest] チョコの箱: 1 段めのごほうび 虹色マカロン {rainbow} → {N(Items.Kind.Rainbow)}");

            // 途中で閉じても、もらえている → お話を読む
            Valentine.Points = 6 * Valentine.PerCell;
            yield return Title(first + 3, 0);
            for (int f = 0; f < 600 && !(Box() != null && Box().panel.activeSelf); f++) yield return null;
            yield return Frames(30);
            yield return Click("ChocoClose");
            yield return Frames(200);
            bool quiet = !Box().panel.activeSelf;
            yield return Click("TitleChocoButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "choco_half.png"), 1179, 2556);
            Debug.Log($"[Playtest] チョコの箱: 途中で閉じても入っている={Box().chocos.Count(c => c.gameObject.activeSelf)}（6） また開かない={quiet} お話が開いた={Stories.IsNew(Stories.Secret)}");
            yield return Click("Prize1");
            yield return new WaitForSeconds(0.3f);
            Debug.Log($"[Playtest] チョコの箱: お話が始まった={PartnerMode.Instance.book.panel.activeSelf} {PartnerMode.Instance.book.Index}（{Stories.Secret}） 箱はかくれた={!Box().card.gameObject.activeSelf}");
            yield return ReadThrough(dir, "secret");
            yield return Frames(5);
            Closed("ないしょのお話 → チョコの箱", !PartnerMode.Instance.book.panel.activeSelf && Box().panel.activeSelf && Box().card.gameObject.activeSelf && Stories.IsRead(Stories.Secret));
            yield return Click("ChocoOkButton");

            // いっぱいになると、お店が開く
            Valentine.Points = Valentine.Cells * Valentine.PerCell;
            yield return Title(first + 7, 0);
            for (int f = 0; f < 600 && !(Box() != null && Box().panel.activeSelf); f++) yield return null;
            for (int f = 0; f < 1500 && !Box().ok.activeSelf; f++)
            {
                if (f == 420) yield return Shot(Path.Combine(dir, "choco_full0.png"), 1080, 1920);
                yield return null;
            }
            yield return Frames(20);
            yield return Fitted(Box());
            yield return Sizes(Path.Combine(dir, "choco_full"));
            Debug.Log($"[Playtest] チョコの箱: いっぱい={Valentine.Full} 猫パンチ {paw} → {N(Items.Kind.Paw)} 数={Box().left.text}");
            yield return Click("ChocoOkButton");
            yield return Frames(6);
            var shops = StageFlow.Instance.shops;
            bool opened = shops.panel.activeSelf, key = shops.cards[6].locked.gameObject.activeSelf;
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "choco_shop0.png"), 1080, 1920);
            yield return Frames(120);
            yield return Sizes(Path.Combine(dir, "choco_shop"));
            Debug.Log($"[Playtest] チョコの箱: お店が開いた={opened} はじめは かぎつき={key} かぎが外れた={!shops.cards[6].locked.gameObject.activeSelf} ことば={shops.note.text.Replace("\n", "")}");
            yield return Click("Shop6");
            yield return Frames(220);
            yield return Shot(Path.Combine(dir, "choco_shop_title.png"), 1179, 2556);
            Debug.Log($"[Playtest] チョコの箱: ショコラ工房にいる={Shops.Current == 6 && !shops.panel.activeSelf} もう知らせない={!Shops.News && !Box().panel.activeSelf} 全部入ったあとはたまらない={Collected() == 0}");

            // 期間が終わったあと: もらった人には、お店もお話も残る
            yield return Title(after, 200);
            shops = StageFlow.Instance.shops;
            bool hidden = !Box().button.gameObject.activeSelf;
            yield return Click("TitleShopButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "choco_after_shop.png"), 1080, 1920);
            bool keep = shops.cards[6].root.gameObject.activeSelf && Shops.Current == 6;
            yield return Click("ShopClose");
            yield return Click("TitlePartnerButton");
            yield return Frames(30);
            yield return Click("StoryShelfButton");
            yield return Frames(40);
            yield return Sizes(Path.Combine(dir, "choco_shelf"));
            Debug.Log($"[Playtest] チョコの箱: 終わったらボタンは消える={hidden} お店は残る={keep} お話も残る={PartnerMode.Instance.book.shelf.cards[Stories.Secret].root.gameObject.activeSelf}");
            yield return Click("StoryShelfClose");
            yield return Frames(3);
            yield return Click("PartnerClose");

            // まだ入れていないチョコは、終わったあとでも入れられる
            Set(2, 1, 2);
            Shops.Current = 0;
            yield return Title(after, 0);
            for (int f = 0; f < 600 && !(Box() != null && Box().panel.activeSelf); f++) yield return null;
            for (int f = 0; f < 600 && !Box().ok.activeSelf; f++) yield return null;
            yield return Frames(200);
            yield return Fitted(Box());
            yield return Shot(Path.Combine(dir, "choco_over.png"), 1080, 1920);
            Debug.Log($"[Playtest] チョコの箱: 終わったあとに入れた={Valentine.Shown}（2） ことば={Box().note.text}");
            yield return Click("ChocoOkButton");
            yield return Frames(5);
            yield return Click("TitleShopButton");
            yield return Frames(30);
            shops = StageFlow.Instance.shops;
            yield return Shot(Path.Combine(dir, "choco_none_shop.png"), 1080, 1920);
            Debug.Log($"[Playtest] チョコの箱: もらっていない人には、終わったあと見せない お店={!shops.cards[6].root.gameObject.activeSelf} お話={!Stories.IsVisible(Stories.Secret)}");
            yield return Click("ShopClose");
            // 期間中で、まだ開いていないとき
            Set(1, 1, 2);
            yield return Title(first + 1, 100);
            yield return Click("TitleShopButton");
            yield return Frames(30);
            yield return Sizes(Path.Combine(dir, "choco_locked_shop"));
            yield return Click("Shop6");
            yield return Frames(30);
            Debug.Log($"[Playtest] チョコの箱: かぎつきのお店を押した={StageFlow.Instance.shops.note.text.Replace("\n", "")}");
            yield return Click("ShopClose");
            yield return Click("TitlePartnerButton");
            yield return Frames(30);
            yield return Click("StoryShelfButton");
            yield return Frames(40);
            yield return Click($"Story{Stories.Secret}");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "choco_locked_shelf.png"), 1080, 1920);
            Debug.Log($"[Playtest] チョコの箱: かぎつきのお話を押した={PartnerMode.Instance.book.shelf.note.text}");
            yield return Click("StoryShelfClose");
            yield return Frames(3);
            yield return Click("PartnerClose");

            Set(0, 0, 0);
            Progress.Save("shop_seen_Choco", 0);
            Progress.Save($"story_{Stories.Secret}", 0);
            ChocoBox.Announce = Shops.Announce = false;
            DailyMenu.Forced = -1;
            StageFlow.Instance.ToTitle();
            yield return Frames(30);

            static int Collected()
            {
                int before = Valentine.Points;
                ChocoBox.Instance.Collect(9, Vector3.zero);
                return Valentine.Points - before;
            }
        }

        // 得点は 1 つずつ数え上がる。途中でまた増えても、戻らずに続きから
        // タイムアタック: 入口 → 最初の 1 投で時計が動く → ポーズで止まり、お菓子が隠れる → 残り 10 秒 → 時間切れ → メダル
        private static IEnumerator CheckTimeAttack(string dir)
        {
            void Must(string what, bool ok)
            {
                Debug.Log($"[Playtest] タイムアタック: {what}={ok}");
                if (!ok) Debug.LogError($"[Playtest] タイムアタックがおかしい: {what}");
            }
            static int Shown() => SweetController.All.Count(s => s.GetComponentsInChildren<Renderer>().Any(r => r.enabled));
            var left = typeof(TimeAttack).GetProperty("Left");
            int endless = Progress.Best;
            Items.Give(Items.Kind.Rainbow);
            Items.Give(Items.Kind.Paw);
            Items.Give(Items.Kind.Swap);
            StageFlow.Instance.ToSelect();
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "timed_select.png"), 1080, 1920);
            yield return Click("FreePlay");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "timed_modes.png"), 1080, 1920);
            FindFirstObjectByType<PauseMenu>().Back();
            Must("「戻る」で選択画面に戻る", !StageFlow.Instance.modes.panel.activeSelf && StageFlow.Current == StageFlow.Select);
            yield return Click("FreePlay");
            yield return Frames(30);
            yield return Click("ModeClose");
            Must("× で閉じる", !StageFlow.Instance.modes.panel.activeSelf);
            yield return Click("FreePlay");
            yield return Frames(30);
            yield return Click("TimeAttack");
            yield return Frames(60);
            Must("始まった", StageFlow.Current == StageFlow.Timed && !StageFlow.Instance.modes.panel.activeSelf);
            var timed = TimeAttack.Instance;
            var gm = GameManager.Instance;
            var input = FindFirstObjectByType<InputHandler>();
            var spawner = input.spawner;
            Must("投げるまで時計は動かない", timed.Left == TimeAttack.Seconds && StageFlow.Instance.throwsText.text == "3:00");
            Must("アイテムは出ない", StageFlow.Instance.items.buttons.All(b => !b.root.activeSelf) && spawner.swapText.text == "×3");
            yield return Shot(Path.Combine(dir, "timed_start.png"), 1080, 1920);
            float began = -1f;
            IEnumerator Throw(int count)
            {
                for (int i = 0; i < count && !gm.IsGameOver && !timed.Closed; i++)
                {
                    while (spawner.Current == null && !gm.IsGameOver && !timed.Closed) yield return null;
                    if (spawner.Current == null) yield break;
                    ShotOracle.Aim(input);
                    input.PlaceLauncher();
                    spawner.Throw(input.ThrowVelocity(spawner.Current.data.radius));
                    if (began < 0f) began = Time.time;
                    yield return Frames(30);
                }
            }
            yield return Throw(1);
            yield return Shot(Path.Combine(dir, "timed_go.png"), 1080, 1920);
            yield return Throw(17);
            Must($"時計が合っている（{Time.time - began:0.00} 秒 / {timed.Elapsed:0.00} 秒）", Mathf.Abs(Time.time - began - timed.Elapsed) < 0.1f);
            yield return Shot(Path.Combine(dir, "timed_play.png"), 1080, 1920);

            int sweets = Shown();
            yield return Click("PauseButton");
            yield return null;
            float before = timed.Left;
            yield return Frames(30);
            Must($"ポーズで止まり、お菓子が隠れる（{sweets} → {Shown()} 個）", timed.Left == before && Shown() == 0 && sweets > 1 && !spawner.nextCard.gameObject.activeSelf);
            yield return Shot(Path.Combine(dir, "timed_pause.png"), 1080, 1920);
            yield return Click("ResumeButton");
            yield return Frames(2);
            Must($"再開で戻る（{Shown()} 個）", Shown() == SweetController.All.Count && Shown() > 1 && spawner.nextCard.gameObject.activeSelf);

            // 本物の指の動き: 早く離しても、間が来るまで飛ばない。出る前から触り始めても、ねらえる
            // 裏で動く Unity は画面が手前に無いので、そのままだと入力が捨てられる
            var inputs = UnityEngine.InputSystem.InputSystem.settings;
            var (wasBack, wasEditor) = (inputs.backgroundBehavior, inputs.editorInputBehaviorInPlayMode);
            inputs.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            inputs.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
            mouse.MakeCurrent();
            Vector2 finger = Vector2.zero;
            void Finger(Vector2 point, bool down)
            {
                var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = point, delta = down && mouse.leftButton.isPressed ? point - finger : Vector2.zero }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, down);
                finger = point;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, state);
            }
            while (spawner.Current == null || !spawner.Ready) yield return null;
            var touch = new Vector2(Screen.width * 0.5f, Screen.height * 0.25f);
            var gaps = new System.Collections.Generic.List<float>();
            float last = -1f;
            for (int i = 0; i < 4; i++)
            {
                int used = StageFlow.Instance.Used;
                float aim = input.Aim;
                Finger(touch, true);
                yield return Frames(3);
                Finger(touch + Vector2.right * (Screen.width * (i % 2 == 0 ? 0.2f : -0.2f)), true);
                yield return Frames(3);
                bool moved = Mathf.Abs(input.Aim - aim) > 0.1f, empty = spawner.Current == null;
                for (int f = 0; f < 60 && spawner.Current == null; f++) yield return null;
                yield return null;
                Finger(touch, false);
                for (int f = 0; f < 200 && StageFlow.Instance.Used == used; f++) yield return null;
                if (last > 0f) gaps.Add(Time.time - last);
                last = Time.time;
                if (!moved || StageFlow.Instance.Used != used + 1) Debug.LogError($"[Playtest] 指で投げられない: ねらえた={moved} 手元が空のうちに触った={empty} 投げた={StageFlow.Instance.Used - used}");
            }
            Must($"急いで投げても {TimeAttack.Instance.throwInterval} 秒の間があく（{string.Join(" ", gaps.Select(g => g.ToString("0.00")))}）", gaps.All(g => g >= TimeAttack.Instance.throwInterval - 0.02f && g < TimeAttack.Instance.throwInterval + 0.1f));
            UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            (inputs.backgroundBehavior, inputs.editorInputBehaviorInPlayMode) = (wasBack, wasEditor);

            gm.AddScore(Mathf.Max(0, TimeAttack.Goals[0] - gm.Score));
            yield return Frames(70);
            Must("銅メダルに色がつく", StageFlow.Instance.liveStars[0].sprite == timed.medalOn[0] && StageFlow.Instance.liveStars[1].sprite == timed.medalOff);
            foreach (var (at, name) in new[] { (61f, "evening"), (31f, "night") })
            {
                left.SetValue(timed, at);
                yield return Throw(4);
                yield return Shot(Path.Combine(dir, $"timed_{name}.png"), 1080, 1920);
            }

            int ticks = SoundPlayer.TickCount, bells = SoundPlayer.TimeUpCount, sad = SoundPlayer.GameOverCount;
            left.SetValue(timed, 11f);
            for (int f = 0; f < 900 && timed.Left > 0f; f++)
            {
                if (f % 70 == 0 && spawner.Current != null)
                {
                    ShotOracle.Aim(input);
                    input.PlaceLauncher();
                    spawner.Throw(input.ThrowVelocity(spawner.Current.data.radius));
                }
                if (Mathf.Abs(timed.Left - 8.7f) < 0.009f) yield return Shot(Path.Combine(dir, "timed_count9.png"), 1080, 1920);
                if (Mathf.Abs(timed.Left - 2.7f) < 0.009f)
                {
                    Debug.Log($"[Playtest] タイムアタック: 残り 3 秒 {Music.State}");
                    yield return Shot(Path.Combine(dir, "timed_count3.png"), 1080, 1920);
                }
                yield return null;
            }
            yield return Frames(5);
            Must($"時計の音 {SoundPlayer.TickCount - ticks} 回、ベル {SoundPlayer.TimeUpCount - bells} 回", SoundPlayer.TickCount - ticks == 10 && SoundPlayer.TimeUpCount - bells == 1);
            Must("時間が来たら、手元のお菓子がなくなる", timed.Closed && !gm.IsGameOver && spawner.Current == null);
            yield return Shot(Path.Combine(dir, "timed_stop.png"), 1080, 1920);
            float closed = Time.time;
            while (!gm.IsGameOver) yield return null;
            Must($"落ち着いてから終わる（{Time.time - closed:0.0} 秒）、残念な音は鳴らない", spawner.Current == null && Time.time - closed is > 1f and < 7.5f && SoundPlayer.GameOverCount == sad);
            int score = gm.Score;
            yield return Frames(260);
            Must($"記録 {TimeAttack.Best:N0}", TimeAttack.Best == score && StageFlow.Instance.resultScore.text == score.ToString("N0") && StageFlow.Instance.resultInfo.text == "新記録！");
            yield return Shot(Path.Combine(dir, "timed_result.png"), 1080, 1920);

            yield return Click("ResultRetryButton");
            yield return Frames(40);
            Must("もう一度で 3 分に戻る", StageFlow.Current == StageFlow.Timed && TimeAttack.Instance.Left == TimeAttack.Seconds && GameManager.Instance.Score == 0);
            foreach (var (points, name) in new[] { (30, "low"), (TimeAttack.Goals[2] + 500, "gold") })
            {
                GameManager.Instance.AddScore(points);
                GameManager.Instance.End(false, Words.Overflow);
                yield return Frames(300);
                yield return Shot(Path.Combine(dir, $"timed_{name}.png"), 1080, 1920);
                if (points == 30) StageFlow.Instance.Retry();
                yield return Frames(30);
            }
            Must("ベストは下がらない", TimeAttack.Best == Mathf.Max(score, TimeAttack.Goals[2] + 500) && Progress.Best == endless);
            yield return Click("ResultStagesButton");
            yield return Frames(30);
            yield return Click("FreePlay");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "timed_modes_best.png"), 1080, 1920);
            yield return Click("Endless");
            yield return Frames(30);
            Must("エンドレスも始まる", StageFlow.Current == StageFlow.Endless && GameManager.Instance.scoreText.gameObject.activeSelf && !StageFlow.Instance.throwsCard.activeSelf && !StageFlow.Instance.cat.gameObject.activeSelf);
        }

        private static IEnumerator CheckScore(string dir)
        {
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            var gm = GameManager.Instance;
            static int Seen() => int.Parse(GameManager.Instance.scoreText.text, System.Globalization.NumberStyles.Any);
            foreach (int add in new[] { 5, 70, 2500 })
            {
                int from = Seen(), last = from, steps = 0, frames = 0, jump = 0;
                bool back = false;
                gm.AddScore(add);
                while (Seen() != gm.Score && frames < 300)
                {
                    yield return null;
                    frames++;
                    if (add == 2500 && frames is 6 or 14 or 26) yield return Shot(Path.Combine(dir, $"score_{frames:00}.png"), 1080, 1920);
                    if (add == 2500 && frames == 20) gm.AddScore(300);
                    int now = Seen();
                    if (now != last) steps++;
                    back |= now < last;
                    jump = Mathf.Max(jump, now - last);
                    last = now;
                }
                yield return Frames(20); // 数が届いてから、大きさが戻りきるまで
                if (back || Seen() != gm.Score || gm.scoreText.transform.localScale != Vector3.one) Debug.LogError($"[Playtest] 得点の数え上げがおかしい: {from} → {Seen()}（{gm.Score}） 戻った={back} 大きさ={gm.scoreText.transform.localScale.x}");
                Debug.Log($"[Playtest] 得点の数え上げ: {from:N0} → {Seen():N0} {frames / 60f:0.00}秒 {steps}段階 一度に増えた最大={jump}");
            }
            gm.AddScore(1000); // 数え上げの途中で終わっても、結果は正しい
            yield return Frames(3);
            int half = Seen();
            gm.End(false, Words.Overflow);
            Debug.Log($"[Playtest] 得点の数え上げ: 途中で終わる {half:N0} → {Seen():N0}（{gm.Score:N0}）");
            yield return Frames(200);
        }

        // エンドレス: 一番大きいケーキができると、奥のケーキへ飛んでいってパーティーになる
        private static IEnumerator CheckFinale(string dir)
        {
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            int last = MergeSystem.Instance.tiers.Length;
            static int Score() => GameManager.Instance.Score;
            foreach (float z in new[] { 4.4f, 1.4f }) // 奥でできたときと、手前でできたとき
            {
                yield return Pair(3, 1.7f, z - 2.6f);
                yield return Frames(60);
                int before = Score(), parties = MergeSystem.Finales, clears = SoundPlayer.ClearCount;
                yield return Pair(last - 1, 0f, z);
                string tag = z > 3f ? "finale" : "finale_near";
                float loudest = 0f;
                var heard = new float[1024];
                for (int n = 0; n < 14; n++)
                {
                    AudioListener.GetOutputData(heard, 0);
                    loudest = Mathf.Max(loudest, heard.Max(Mathf.Abs));
                    yield return Frames(n < 10 ? 9 : 30);
                    yield return Shot(Path.Combine(dir, $"{tag}{n:00}.png"), 1080, 1920);
                }
                yield return Shot(Path.Combine(dir, $"{tag}_iphone.png"), 1179, 2556);
                yield return Frames(120);
                Debug.Log($"[Playtest] パソコンから出る音: 音量={AudioListener.volume} いちばん大きい音={loudest:0.0000}（0 なら無音）");
                Debug.Log($"[Playtest] 最後のケーキ（z={z}）: パーティー={MergeSystem.Finales - parties}回 ファンファーレ={SoundPlayer.ClearCount - clears}回 カウンターから消えた={SweetController.All.All(s => s.data.tier != last)} ほかは残った={SweetController.All.Count(s => s.Launched)} 得点={Score() - before} 続けられる={!GameManager.Instance.IsGameOver} 猫がひっこんだ={StageFlow.Instance.finaleCats.All(c => !c.gameObject.activeSelf)}");
            }
        }

        // 結果の画面: エンドレス（記録更新・更新なし・パーティーあり）と、注文が残ったステージ
        private static IEnumerator CheckResults(string dir)
        {
            foreach (var (stage, name) in new[] { (0, "record"), (0, "endless"), (0, "party"), (4, "stage") })
            {
                StageFlow.Instance.Play(stage);
                yield return Frames(40);
                if (stage > 0)
                {
                    yield return Click("StartButton");
                    yield return Frames(20);
                }
                else yield return Pair(name == "record" ? 8 : name == "party" ? 10 : 6, 0f, 4f);
                yield return Frames(name == "party" ? 330 : 60); // パーティーが終わるまで
                int fanfare = SoundPlayer.ClearCount;
                GameManager.Instance.End(false, stage > 0 ? Words.OutOfThrows : Words.Overflow);
                yield return Frames(75);
                yield return Shot(Path.Combine(dir, $"result_{name}0.png"), 1080, 1920);
                yield return Frames(80);
                yield return Shot(Path.Combine(dir, $"result_{name}.png"), 1080, 1920);
                yield return Shot(Path.Combine(dir, $"result_{name}_iphone.png"), 1179, 2556);
                var flow = StageFlow.Instance;
                Debug.Log($"[Playtest] 結果の画面 {name}: 得点={flow.resultScore.text}（{GameManager.Instance.Score:N0}） {flow.resultInfo.text} / {flow.resultBoxTitle.text} {flow.resultBoxName.text} {string.Join(" ", flow.resultSlots.Where(s => s.count.isActiveAndEnabled).Select(s => s.count.text))} ファンファーレ={SoundPlayer.ClearCount - fanfare}");
            }
        }

        // 日本語にしたボタンや見出しの、おさまり
        private static IEnumerator CheckWords(string dir)
        {
            StageFlow.Instance.ToTitle();
            yield return Frames(100);
            yield return Shot(Path.Combine(dir, "word_title.png"), 1080, 1920);
            StageFlow.Instance.ToSelect();
            yield return Frames(60);
            yield return Shot(Path.Combine(dir, "word_select.png"), 1080, 1920);
            StageFlow.Instance.Play(10);
            yield return Frames(60);
            yield return Shot(Path.Combine(dir, "word_intro.png"), 1080, 1920);
            yield return Click("StartButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "word_play.png"), 1080, 1920);
            yield return Click("PauseButton");
            yield return Frames(10);
            yield return Shot(Path.Combine(dir, "word_pause.png"), 1080, 1920);
            yield return Click("PauseClose");
            GameManager.Instance.End(true, Words.Clear);
            for (int f = 0; f < 900 && !StageFlow.Instance.resultPanel.activeSelf; f++) yield return null;
            yield return Frames(150);
            yield return Shot(Path.Combine(dir, "word_clear.png"), 1080, 1920);
        }

        // おたすけハート: 画面ごとの札と、おねだりの「もうちょっと！」
        // このアプリについて: 開く・閉じる・プライバシーポリシーの行き先
        private static IEnumerator CheckAbout(string dir)
        {
            DailyMenu.Forced = 1091;
            Progress.Save("stamp_day", 1091);
            Progress.Save("howto_done", 1);
            Progress.Save("star_total", 0);
            Progress.Save("gifts", 0);
            StageFlow.Instance.ToTitle();
            yield return Frames(120);
            var about = FindFirstObjectByType<TitleView>().about;
            string went = null;
            About.Browse = url => went = url;
            foreach (string url in new[] { "", About.PolicyUrl })
            {
                About.TestUrl = url;
                went = null;
                yield return Click("InfoButton");
                yield return Frames(40);
                yield return Click("PolicyButton");
                Debug.Log($"[Playtest] このアプリについて: 開いた={about.panel.activeSelf} {about.version.text} {about.policyLabel.text} 押せる={about.policy.interactable}（{url != ""}） 行き先={went ?? "なし"}");
                string tag = url == "" ? "about_soon" : "about";
                yield return Shot(Path.Combine(dir, tag + ".png"), 1080, 1920);
                yield return Shot(Path.Combine(dir, tag + "_iphone.png"), 1179, 2556);
                yield return Click("AboutClose");
                yield return Frames(5);
                Closed("このアプリについて → タイトル", !about.panel.activeSelf && StageFlow.Current == StageFlow.Title);
            }
            yield return Shot(Path.Combine(dir, "about_title.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "about_title_iphone.png"), 1179, 2556);
            yield return Shot(Path.Combine(dir, "about_title_ipad.png"), 1536, 2048);
            yield return Shot(Path.Combine(dir, "about_title_ipad.png"), 1536, 2048);
            About.TestUrl = null;
            About.Browse = Application.OpenURL;
        }

        // 評価のお願い: 条件がそろったときだけ、お祝いのあとに 1 回。お店のお知らせと重なるとき、準備が間に合わないとき、間があいていないときは頼まない
        private static IEnumerator CheckReview()
        {
            ReviewAsk.Testing = true;
            DailyMenu.Forced = 1000;
            Progress.Save("howto_done", 1);
            void Reset(int cleared, int visits, int count, int day)
            {
                for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", i <= cleared ? 1 : 0);
                Progress.Save("stamps", visits);
                Progress.Save("review_count", count);
                Progress.Save("review_day", day);
                Progress.Save("star_total", 0);
                Progress.Save("gifts", 0);
            }
            IEnumerator Clear(string name, int expected, int stage = 4, bool clear = true, bool slow = false, int used = 0, bool shop = false)
            {
                Shops.Announce = shop;
                if (shop) Progress.Save("shop_seen", 0);
                ReviewAsk.Fake = !slow;
                Progress.Save("star_total", 0); // プレゼントの箱が開かないように
                if (stage == StageFlow.Daily) DailyMenu.Begin();
                int before = ReviewAsk.Asked;
                StageFlow.Instance.Play(stage);
                yield return Frames(40);
                yield return Click("StartButton");
                yield return Frames(20);
                for (int i = 0; i < used; i++) StageFlow.Instance.OnThrown();
                GameManager.Instance.End(clear, clear ? Words.Clear : Words.OutOfThrows);
                int at = -1;
                bool full = false;
                for (int f = 0; f < 60 * 9; f++)
                {
                    yield return null;
                    if (at >= 0 || ReviewAsk.Asked == before) continue;
                    at = f;
                    full = StageFlow.Instance.resultPanel.activeSelf && StageFlow.Instance.resultStars.All(s => s.sprite == StageFlow.Instance.starOn);
                }
                int asked = ReviewAsk.Asked - before;
                Debug.Log($"[Playtest] 評価のお願い {name}: 頼んだ={asked} 正しい={asked == expected}{(asked > 0 ? $" 結果の画面で星がそろってから={full}" : "")} 記録={Progress.Load("review_count")}回 {Progress.Load("review_day")}日");
            }
            Reset(10, 2, 0, 0);
            yield return Clear("条件がそろった", 1);
            yield return Clear("同じ日にもう一度", 0);
            Reset(10, 2, 1, 1000 - ReviewAsk.Gap + 1);
            yield return Clear("間があと 1 日", 0);
            Reset(10, 2, 1, 1000 - ReviewAsk.Gap);
            yield return Clear("間があいた", 1);
            Reset(10, 2, ReviewAsk.Most, 0);
            yield return Clear("回数の上限", 0);
            Reset(8, 2, 0, 0);
            yield return Clear("ステージがまだ少ない", 0);
            Reset(10, 1, 0, 0);
            yield return Clear("はじめての日", 0);
            Reset(10, 2, 0, 0);
            yield return Clear("星 2 つ以下", 0, used: Stages.All[3].star3 + 1);
            yield return Clear("失敗した", 0, clear: false);
            yield return Clear("準備が間に合わない", 0, slow: true);
            yield return Clear("日替わり", 0, stage: StageFlow.Daily);
            Reset(13, 2, 0, 0); // 星 3 つを足すと 15。海辺のカフェが開く
            yield return Clear("お店のお知らせと重なる", 0, shop: true);
            Shops.Announce = false;
            yield return Clear("そのあとの次の機会", 1);
            ReviewAsk.Testing = Shops.Announce = false;
            ReviewAsk.Fake = true;
        }

        private static IEnumerator CheckHelp(string dir)
        {
            DailyMenu.Forced = 1091;
            void SetLeft(int left)
            {
                Progress.Save("encore_day", 1091);
                Progress.Save("encore_used", Encore.PerDay - left);
            }
            static int Lit(HelpHearts h) => h.hearts.Count(i => i.sprite == h.on);
            static HelpHearts Here() => FindObjectsByType<HelpHearts>(FindObjectsSortMode.None).First(h => h.transform.lossyScale.x > 0f);
            IEnumerator Shots(string name)
            {
                yield return Shot(Path.Combine(dir, $"help_{name}.png"), 1080, 1920);
                yield return Shot(Path.Combine(dir, $"help_{name}_iphone.png"), 1179, 2556);
                yield return Shot(Path.Combine(dir, $"help_{name}_ipad.png"), 1536, 2048);
                yield return Frames(3); // 縦横比が大きく変わった直後は、並べ直すのに数コマかかる
                yield return Shot(Path.Combine(dir, $"help_{name}_ipad.png"), 1536, 2048);
            }
            Progress.Save("howto_done", 0);
            for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", 0);
            StageFlow.Instance.ToTitle();
            yield return Frames(100);
            Debug.Log($"[Playtest] おたすけ: はじめての人のタイトルには出さない={!FindFirstObjectByType<TitleView>().help.gameObject.activeSelf}");
            Progress.Save("howto_done", 1);
            Progress.Save("stamp_day", 1091); // スタンプカードと、たまった星のプレゼントが開かないように
            Progress.Save("star_total", 0);
            Progress.Save("gifts", 0);
            foreach (int left in new[] { 3, 1, 0 })
            {
                SetLeft(left);
                StageFlow.Instance.ToTitle();
                yield return Frames(100);
                string at = $"タイトル={Lit(Here())}";
                if (left != 1) yield return Shots($"title{left}");
                yield return Click("HelpButton");
                yield return Frames(30);
                at += $" 吹き出し={Here().bubble.gameObject.activeSelf}（{Here().text.text.Replace("\n", " ")}）";
                if (left != 1) yield return Shots($"title{left}_talk");
                yield return Click("HelpButton");
                yield return Frames(3);
                at += $" 閉じた={!Here().bubble.gameObject.activeSelf}";
                yield return Click("TitlePartnerButton");
                yield return Frames(40);
                at += $" / 相方選び={Lit(Here())} 札は1つ={FindObjectsByType<HelpHearts>(FindObjectsSortMode.None).Count(h => h.transform.lossyScale.x > 0f) == 1}";
                yield return Shots($"pick{left}");
                yield return Click("PartnerClose");
                yield return Frames(3);
                StageFlow.Instance.ToSelect();
                yield return Frames(50);
                at += $" / 選択={Lit(Here())}";
                yield return Shots($"select{left}");
                yield return Click("HelpButton");
                yield return Frames(30);
                if (left == 3) yield return Shots("select_talk");
                Debug.Log($"[Playtest] おたすけ: 残り {left} → {at}");
                if (left == 0)
                {
                    DailyMenu.Forced++;
                    yield return Frames(3);
                    Debug.Log($"[Playtest] おたすけ: 開いたまま あしたになった={Lit(Here())}（3）");
                    DailyMenu.Forced--;
                }
            }

            // おねだり: ごきげんが 0 → 続ける → ごきげんが 1 もどって次へ → もう一度 0 になると終わる
            Encore.Announce = true;
            StageFlow flow = null;
            PartnerMode mode = null;
            IEnumerator Begin()
            {
                StageFlow.Instance.PlayPartner(1);
                yield return Frames(50);
                flow = StageFlow.Instance;
                mode = PartnerMode.Instance;
            }
            IEnumerator MissAll()
            {
                for (int n = 0; n < 4 && mode.Hearts > 0; n++)
                {
                    int hearts = mode.Hearts;
                    while (mode.Patience > 0) flow.OnThrown();
                    for (int f = 0; f < 600 && mode.Hearts == hearts; f++) yield return null;
                    for (int f = 0; f < 600 && !mode.Asking && !flow.encore.panel.activeSelf && !flow.resultPanel.activeSelf; f++) yield return null;
                }
                yield return Frames(40);
            }
            SetLeft(3);
            Progress.Save("partner_best", 3);
            yield return Begin();
            int servedAt = mode.Served;
            yield return Pair(mode.Want - 1, 0f, 4.4f);
            for (int f = 0; f < 600 && !(mode.Asking && mode.Served > servedAt); f++) yield return null;
            yield return MissAll();
            Debug.Log($"[Playtest] おたすけ おねだり: 0 になる→聞かれる={flow.encore.panel.activeSelf} 終わっていない={!GameManager.Instance.IsGameOver} {flow.encore.title.text} / {flow.encore.ask.text.Replace("\n", " ")} / {flow.encore.boxTitle.text} {flow.encore.served.text} {flow.encore.note.text} / {flow.encore.left.text}");
            yield return Shots("partner");
            yield return Click("EncoreButton");
            yield return Click("EncoreButton"); // 2 度押しても、使うのは 1 つ
            for (int f = 0; f < 600 && flow.encore.Busy; f++) yield return null;
            yield return Frames(20);
            yield return Shot(Path.Combine(dir, "help_partner_go.png"), 1080, 1920);
            var hand = FindFirstObjectByType<SweetSpawner>();
            Debug.Log($"[Playtest] おたすけ おねだり: 続けた ごきげん={mode.Hearts}（1） おねだり中={mode.Asking} 待つ数={mode.Patience} 手元にある={hand.Current != null} 手元は1つ={SweetController.All.Count(s => !s.Launched) == 1} 残り={Encore.Left}（2） 届けた数={mode.Served}（1）");
            yield return MissAll();
            for (int f = 0; f < 300 && !flow.resultPanel.activeSelf; f++) yield return null;
            Debug.Log($"[Playtest] おたすけ おねだり: 2 度めは聞かれない={!flow.encore.panel.activeSelf} 結果={flow.resultPanel.activeSelf} 残り={Encore.Left}（2）");

            // あふれた: 手前をかたづけて、同じおねだりを待ち直す
            yield return Begin();
            int want = mode.Want, given = mode.Patience;
            flow.OnThrown();
            flow.OnThrown();
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = new(i * 0.6f - 0.9f, InputHandler.SurfaceY(-1.9f) + 0.3f, -1.9f);
                var stuck = Instantiate(MergeSystem.Instance.tiers[i + 4].prefab, at, Quaternion.identity);
                stuck.GetComponent<Rigidbody>().isKinematic = true;
                stuck.GetComponent<SweetController>().OnLaunched();
            }
            for (int f = 0; f < 600 && !flow.encore.panel.activeSelf; f++) yield return null;
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "help_partner_over.png"), 1080, 1920);
            Debug.Log($"[Playtest] おたすけ おねだり: あふれた→聞かれる={flow.encore.panel.activeSelf} {flow.encore.title.text} / {flow.encore.ask.text.Replace("\n", " ")}");
            yield return Click("EncoreButton");
            for (int f = 0; f < 600 && flow.encore.Busy; f++) yield return null;
            yield return Frames(200);
            Debug.Log($"[Playtest] おたすけ おねだり: かたづけた 同じおねだり={mode.Want == want} 待つ数={mode.Patience}（{given}） ごきげん={mode.Hearts}（3） まだ続いている={!GameManager.Instance.IsGameOver} 残り={Encore.Left}（1）");

            // おわる → いつもの結果。使い切った日は広告
            yield return Begin();
            yield return MissAll();
            yield return Click("EncoreEndButton");
            for (int f = 0; f < 300 && !flow.resultPanel.activeSelf; f++) yield return null;
            Closed("おねだりの もうちょっと → 結果（おわる）", !flow.encore.panel.activeSelf && flow.resultPanel.activeSelf && Encore.Left == 1);
            SetLeft(0);
            Ads.Fake = Ads.Outcome.Earned;
            yield return Begin();
            yield return MissAll();
            yield return Shots("partner_ad");
            Debug.Log($"[Playtest] おたすけ おねだり: 使い切った日は広告={flow.encore.adButton.activeSelf} {flow.encore.ask.text.Replace("\n", " ")} / {flow.encore.left.text}");
            yield return Click("EncoreAdButton");
            for (int f = 0; f < 60 * 30 && flow.encore.Busy; f++) yield return null;
            yield return Frames(20);
            Debug.Log($"[Playtest] おたすけ おねだり: 広告のあと ごきげん={mode.Hearts}（1） おねだり中={mode.Asking} 手元にある={FindFirstObjectByType<SweetSpawner>().Current != null}");
            Ads.Fake = null;
            yield return Begin();
            yield return MissAll();
            for (int f = 0; f < 300 && !flow.resultPanel.activeSelf; f++) yield return null;
            Debug.Log($"[Playtest] おたすけ おねだり: 広告がない日は、そのまま結果={!flow.encore.panel.activeSelf && flow.resultPanel.activeSelf}");
            SetLeft(3);
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            Debug.Log($"[Playtest] おたすけ: エンドレスでは聞かない={!StageFlow.Instance.encore.Offer(true)}");
            Encore.Announce = false;
        }

        // 「もうちょっと！」: 投げる数がなくなる・手前にあふれる → 続ける / おわる。1 回の挑戦に 1 度、1 日 3 回まで
        private static IEnumerator CheckEncore(string dir)
        {
            Encore.Announce = true;
            DailyMenu.Forced = 1091;
            Progress.Save("encore_day", -1);
            Progress.Save("howto_done", 1);
            StageFlow flow = null;
            InputHandler input = null;
            IEnumerator Begin(int stage, int throws)
            {
                int full = Stages.All[stage - 1].throws;
                Stages.All[stage - 1].throws = throws;
                StageFlow.Instance.Play(stage);
                yield return Frames(40);
                yield return Click("StartButton");
                yield return Frames(30);
                Stages.All[stage - 1].throws = full;
                flow = StageFlow.Instance;
                input = FindFirstObjectByType<InputHandler>();
            }
            IEnumerator ThrowAll()
            {
                for (int n = 0; flow.ThrowsLeft > 0 && n < 20; n++)
                {
                    for (int f = 0; f < 200 && input.spawner.Current == null; f++) yield return null;
                    if (input.spawner.Current == null) yield break;
                    input.SetAim(n % 3 - 1f, 0.7f);
                    yield return null;
                    input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
                }
            }
            IEnumerator Settle(float seconds)
            {
                for (float t = 0f; t < seconds && !flow.encore.panel.activeSelf && !flow.resultPanel.activeSelf; t += Time.deltaTime) yield return null;
                yield return Frames(30);
            }

            // 投げる数がなくなる → 続ける → もう一度なくなると、こんどは終わる
            yield return Begin(12, 2);
            yield return ThrowAll();
            yield return Settle(8f);
            Debug.Log($"[Playtest] もうちょっと: 投げきった→聞かれる={flow.encore.panel.activeSelf} まだ終わっていない={!GameManager.Instance.IsGameOver} {flow.encore.title.text} / {flow.encore.ask.text} / {flow.encore.left.text}");
            yield return Shot(Path.Combine(dir, "encore_throws.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "encore_iphone.png"), 1179, 2556);
            yield return Shot(Path.Combine(dir, "encore_ipad.png"), 1536, 2048);
            yield return Click("EncoreButton");
            yield return Frames(8);
            yield return Shot(Path.Combine(dir, "encore_spend.png"), 1080, 1920);
            yield return Frames(36);
            yield return Shot(Path.Combine(dir, "encore_add.png"), 1080, 1920);
            for (int f = 0; f < 300 && flow.encore.Busy; f++) yield return null;
            yield return Frames(5);
            Debug.Log($"[Playtest] もうちょっと: 続けた 残り={flow.ThrowsLeft}（5） 手元にある={input.spawner.Current != null} 手元は1つ={SweetController.All.Count(s => !s.Launched) == 1} きょうの残り={Encore.Left}（2） 猫がいる={flow.cat.gameObject.activeSelf}");
            yield return ThrowAll();
            int used = flow.Used;
            yield return Settle(8f);
            Debug.Log($"[Playtest] もうちょっと: 2 度めは聞かれない={!flow.encore.panel.activeSelf} 終わった={GameManager.Instance.IsGameOver} 投げた数={used}（7） 題={flow.resultTitle.text}");
            yield return Shot(Path.Combine(dir, "encore_result.png"), 1080, 1920);

            // 手前にあふれる → 猫がかたづけて続く
            yield return Begin(12, 3);
            input.SetAim(0f, 0.6f);
            yield return null;
            input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
            yield return Frames(80);
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = new(i * 0.6f - 0.9f, InputHandler.SurfaceY(-1.9f) + 0.3f, -1.9f);
                var stuck = Instantiate(MergeSystem.Instance.tiers[i].prefab, at, Quaternion.identity);
                stuck.GetComponent<Rigidbody>().isKinematic = true;
                stuck.GetComponent<SweetController>().OnLaunched();
            }
            int before = SweetController.All.Count;
            yield return Settle(8f);
            Debug.Log($"[Playtest] もうちょっと: あふれた→聞かれる={flow.encore.panel.activeSelf} 残り={flow.ThrowsLeft} {flow.encore.title.text} / {flow.encore.ask.text.Replace("\n", " ")}");
            yield return Shot(Path.Combine(dir, "encore_over.png"), 1080, 1920);
            yield return Click("EncoreButton");
            yield return Frames(38);
            yield return Shot(Path.Combine(dir, "encore_tidy.png"), 1080, 1920);
            for (int f = 0; f < 600 && flow.encore.Busy; f++) yield return null;
            yield return Frames(240);
            Debug.Log($"[Playtest] もうちょっと: かたづいた お菓子 {before}→{SweetController.All.Count} 残り={flow.ThrowsLeft}（5） 手元は1つ={SweetController.All.Count(s => !s.Launched) == 1} まだ続いている={!GameManager.Instance.IsGameOver} きょうの残り={Encore.Left}（1）");

            // おわる・戻る: 使った数は減らない
            foreach (bool back in new[] { false, true })
            {
                yield return Begin(12, 1);
                yield return ThrowAll();
                yield return Settle(8f);
                if (back) FindFirstObjectByType<PauseMenu>().Back();
                else yield return Click("EncoreEndButton");
                yield return Settle(4f);
                Closed(back ? "もうちょっと → 結果（戻る）" : "もうちょっと → 結果（おわる）", !flow.encore.panel.activeSelf && flow.resultPanel.activeSelf && Encore.Left == 1);
            }

            // 使い切ると聞かれない。あしたになると、また使える
            Progress.Save("encore_used", 3);
            yield return Begin(12, 1);
            yield return ThrowAll();
            yield return Settle(8f);
            Debug.Log($"[Playtest] もうちょっと: 使い切った日は聞かれない={!flow.encore.panel.activeSelf && flow.resultPanel.activeSelf} あしたの残り={Tomorrow()}（3）");
            static int Tomorrow()
            {
                DailyMenu.Forced++;
                int n = Encore.Left;
                DailyMenu.Forced--;
                return n;
            }

            // 使い切ったあとは、広告を最後まで見ると続けられる
            foreach (Ads.Outcome fake in new[] { Ads.Outcome.Earned, Ads.Outcome.Failed, Ads.Outcome.Closed })
            {
                Ads.Fake = fake;
                int asks = Ads.Prepared;
                yield return Begin(12, 1);
                bool prepared = Ads.Prepared > asks;
                yield return ThrowAll();
                yield return Settle(8f);
                Debug.Log($"[Playtest] 広告: 使い切った日に聞かれる={flow.encore.panel.activeSelf} 先に準備した={prepared} 無料のボタンは出ない={!flow.encore.freeButton.activeSelf && flow.encore.adButton.activeSelf} {flow.encore.ask.text.Replace("\n", " ")} / {flow.encore.adLabel.text} / {flow.encore.left.text}");
                if (fake == Ads.Outcome.Earned)
                {
                    yield return Shot(Path.Combine(dir, "ad_ask.png"), 1080, 1920);
                    yield return Shot(Path.Combine(dir, "ad_iphone.png"), 1179, 2556);
                }
                yield return Click("EncoreAdButton");
                yield return Frames(5);
                FindFirstObjectByType<PauseMenu>().Back(); // 広告が出ているあいだは、おわれない
                Debug.Log($"[Playtest] 広告: 見ているあいだ 出ている={Ads.Showing} 閉じない={flow.encore.panel.activeSelf} 押せない={!flow.encore.adFade.interactable} {flow.encore.adLabel.text}");
                for (int f = 0; f < 60 * 30 && (Ads.Showing || flow.encore.Busy && !flow.encore.panel.activeSelf); f++) yield return null;
                yield return Frames(10);
                if (fake != Ads.Outcome.Closed)
                {
                    Debug.Log($"[Playtest] 広告: {fake} → 続いた 残り={flow.ThrowsLeft}（5） 手元にある={input.spawner.Current != null} まだ終わっていない={!GameManager.Instance.IsGameOver} 無料の残り={Encore.Left}（0）");
                    if (fake != Ads.Outcome.Earned) continue;
                    yield return ThrowAll();
                    yield return Settle(8f);
                    Debug.Log($"[Playtest] 広告: 1 回の挑戦で 2 度は聞かれない={!flow.encore.panel.activeSelf && flow.resultPanel.activeSelf}");
                    continue;
                }
                Debug.Log($"[Playtest] 広告: 途中で閉じた → まだ聞いている={flow.encore.panel.activeSelf} もう一度押せる={flow.encore.adFade.interactable} 残り={flow.ThrowsLeft}（0） {flow.encore.ask.text.Replace("\n", " ")}");
                yield return Shot(Path.Combine(dir, "ad_closed.png"), 1080, 1920);
                Ads.Loading = true;
                yield return Click("EncoreAdButton");
                yield return AdOver();
                Debug.Log($"[Playtest] 広告: 準備ができていないと、押しても何も起きない={!Ads.Showing && flow.encore.panel.activeSelf}");
                Ads.Loading = false;
                yield return Click("EncoreAdButton");
                yield return Frames(5);
                Ads.Loading = true; // 閉じたあと、次の広告が届くまで
                yield return AdOver();
                yield return Frames(10);
                Debug.Log($"[Playtest] 広告: 次の広告を待つあいだ 押せない={!flow.encore.adFade.interactable} {flow.encore.adLabel.text}");
                yield return Shot(Path.Combine(dir, "ad_wait.png"), 1080, 1920);
                Ads.Fake = null;
                Ads.Loading = false;
                yield return Frames(10);
                Debug.Log($"[Playtest] 広告: 次の広告がない ボタンが消える={!flow.encore.adButton.activeSelf} {flow.encore.ask.text.Replace("\n", " ")}");
                yield return Shot(Path.Combine(dir, "ad_none.png"), 1080, 1920);
                yield return Click("EncoreEndButton");
                yield return Settle(4f);
                Closed("広告 → 結果（おわる）", !flow.encore.panel.activeSelf && flow.resultPanel.activeSelf);
            }
            Ads.Fake = Ads.Outcome.Earned;
            yield return Begin(12, 3);
            Debug.Log($"[Playtest] 広告: あふれたとき 聞かれる={flow.encore.Offer(true)}");
            yield return Frames(90);
            Debug.Log($"[Playtest] 広告: {flow.encore.title.text} / {flow.encore.ask.text.Replace("\n", " ")}");
            yield return Shot(Path.Combine(dir, "ad_over.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "ad_ipad.png"), 1536, 2048);
            Ads.Fake = null;

            // 無料の分が残っている日は、広告は出ないし、準備もしない
            Ads.Fake = Ads.Outcome.Earned;
            Progress.Save("encore_used", 2);
            int before2 = Ads.Prepared;
            yield return Begin(12, 1);
            int early = Ads.Prepared - before2;
            yield return ThrowAll();
            yield return Settle(8f);
            bool free = flow.encore.freeButton.activeSelf && !flow.encore.adButton.activeSelf;
            yield return Click("EncoreButton");
            Debug.Log($"[Playtest] 広告: 無料が残っている日 無料のボタン={free} 準備しない={early == 0} 使い切ったら準備する={Ads.Prepared - before2 == 1} 無料の残り={Encore.Left}（0）");
            Ads.Fake = null;

            // 聞いている間に注文がそろったら、クリアになる
            Progress.Save("encore_used", 0);
            yield return Begin(1, 1);
            yield return ThrowAll();
            yield return Settle(8f);
            bool asked = flow.encore.panel.activeSelf;
            foreach (var (tier, count) in flow.Missing().ToArray())
                for (int i = 0; i < count; i++) flow.TryDeliver(MergeSystem.Instance.tiers[tier - 1], new Vector3(0f, 1f, 3f));
            for (int f = 0; f < 900 && !flow.resultPanel.activeSelf; f++) yield return null;
            Debug.Log($"[Playtest] もうちょっと: 聞いている間にそろった 聞かれていた={asked} 閉じた={!flow.encore.panel.activeSelf} クリア={GameManager.Instance.Cleared} きょうの残り={Encore.Left}（3）");

            // エンドレスでは聞かれない
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            Debug.Log($"[Playtest] もうちょっと: エンドレスでは聞かれない={!StageFlow.Instance.encore.Offer(true)}");
            Encore.Announce = false;
            DailyMenu.Forced = -1;
        }

        // お話の画面の、ことばの所を押す
        private static IEnumerator TapStory()
        {
            Camera cam = Camera.main;
            var book = PartnerMode.Instance.book;
            var canvas = GameObject.Find("HUD").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            yield return null;
            cam.Render();
            yield return null;
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                { position = RectTransformUtility.WorldToScreenPoint(cam, book.caption.rectTransform.TransformPoint(book.caption.rectTransform.rect.center)) };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().Raycast(data, hits);
            if (hits.Count == 0 || hits[0].gameObject.name != "StoryTap") Debug.LogError($"[Playtest] お話 を押せない（一番手前: {(hits.Count > 0 ? hits[0].gameObject.name : "なし")}）");
            else UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            yield return null;
        }

        // 開いているお話を最後まで読む。1 ページずつ画像に残し、はみ出しも調べる
        private static IEnumerator ReadThrough(string dir, string name)
        {
            var book = PartnerMode.Instance.book;
            int pages = Stories.All[book.Index].pages.Length;
            Time.captureDeltaTime = 1f / 60f; // 画像を書き出す重いコマで、文字が一気に進まないようにする
            for (int guard = 0; guard < pages + 3 && book.panel.activeSelf; guard++)
            {
                yield return new WaitForSeconds(0.2f); // めくった直後は、続けて押しても進まない
                int page = book.Page;
                bool full = true;
                if (book.text.textInfo.characterCount > 14) // 途中で押すと、全部出る（短いことばは、押す前に出終わる）
                {
                    bool typing = book.Typing;
                    yield return TapStory();
                    yield return Frames(3);
                    full = typing && !book.Typing && book.Page == page;
                }
                else while (book.Typing) yield return null;
                if (page >= 0 && page < pages && Stories.All[book.Index].pages[page] is { } moving && (moving.act == Stories.Act.Toss || moving.fx == Stories.Fx.Shooting))
                {
                    yield return new WaitForSeconds(moving.act == Stories.Act.Toss ? 0.2f : 0.35f); // 動いている途中
                    yield return Shot(Path.Combine(dir, $"{name}_{page + 1}_mid.png"), 1080, 1920);
                }
                yield return new WaitForSeconds(page >= 0 && page < pages && Stories.All[book.Index].pages[page] is var p && (p.act != Stories.Act.Stay || p.fx != Stories.Fx.None) ? 0.9f : 0.5f);
                book.text.ForceMeshUpdate();
                if (book.text.isTextOverflowing || book.text.fontSize < 40f || book.text.textInfo.lineCount > 3) Debug.LogError($"[Playtest] お話の文字がおかしい: {book.Index} の {page}: {book.text.fontSize:0} {book.text.textInfo.lineCount}行 {book.text.text}");
                if (!full) Debug.LogError($"[Playtest] お話の文字の出かたがおかしい: {book.Index} の {page}");
                yield return Shot(Path.Combine(dir, $"{name}_{page + 1}.png"), 1080, 1920);
                yield return TapStory();
                yield return Frames(2);
                if (book.panel.activeSelf && book.Page != page + 1) Debug.LogError($"[Playtest] お話が進まない: {book.Index} の {page} → {book.Page}");
            }
        }

        // お話: 仲良しのハートで開く → おねだりの結果で続けて読める → 本だなで読む → 全部読むと最後のお話
        private static IEnumerator CheckStories(string dir)
        {
            void Clear()
            {
                for (int i = 0; i < Stories.All.Length; i++) Progress.Save($"story_{i}", 0);
                for (int i = 0; i < 3; i++)
                {
                    Progress.Save($"bond_{i}", 0);
                    Progress.Save($"bond_new_{i}", 0);
                }
            }
            Progress.Save("howto_done", 1);
            Progress.Save("partner_seen", 1);
            Progress.Save("shop", 0);
            Clear();
            Stories.Announce = true;
            StageFlow.Instance.ToTitle();
            yield return Frames(120);
            var title = FindFirstObjectByType<TitleView>();
            StoryShelf Shelf() => PartnerMode.Instance.book.shelf;
            Debug.Log($"[Playtest] お話: まだ開いていない NEW なし={!title.picker.fresh.activeSelf && !Stories.News}");
            yield return Click("TitlePartnerButton");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "story_picker.png"), 1080, 1920);
            yield return Click("StoryShelfButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "story_shelf0.png"), 1080, 1920);
            yield return Click("Story3");
            yield return Frames(10);
            string need = Shelf().note.text;
            yield return Click("Story9");
            yield return Frames(20);
            Debug.Log($"[Playtest] お話: 開いていないと読めない={!PartnerMode.Instance.book.panel.activeSelf} ことば={need} / {Shelf().note.text}");
            yield return Click("StoryShelfClose");
            yield return Frames(3);
            Closed("本だな → 相方選び", !Shelf().panel.activeSelf && title.picker.panel.activeSelf && title.picker.card.gameObject.activeInHierarchy);

            // おねだりで 6 こ届けて終わる → プレゼントのあと、1 話めが開く
            Progress.Save("bond_1", 2);
            StageFlow.Instance.PlayPartner(1);
            yield return Frames(60);
            var partner = PartnerMode.Instance;
            for (int i = 0; i < 6; i++) partner.Count();
            GameManager.Instance.End(false, PartnerMode.Over);
            var items = StageFlow.Instance.items;
            for (int f = 0; f < 2400 && !partner.book.panel.activeSelf; f++)
            {
                if (items.giftPanel.activeSelf && items.giftOk.activeSelf) items.GiftOk();
                yield return null;
            }
            Debug.Log($"[Playtest] お話: 仲良しになって開いた={partner.book.panel.activeSelf} お話={partner.book.Index}（3） 届けた数={PartnerMode.Bond(1)}");
            yield return Frames(20);
            yield return Shot(Path.Combine(dir, "story_iphone.png"), 1179, 2556);
            yield return Shot(Path.Combine(dir, "story_ipad.png"), 1536, 2048);
            yield return TapStory();
            yield return Click("StoryClose");
            yield return Frames(3);
            Closed("お話の途中 → 結果", !partner.book.panel.activeSelf && StageFlow.Instance.resultPanel.activeSelf);
            Debug.Log($"[Playtest] お話: 途中で閉じたら、まだ NEW={Stories.IsNew(3)}");
            yield return Click("ResultClose");
            yield return Frames(90);
            title = FindFirstObjectByType<TitleView>();
            Debug.Log($"[Playtest] お話: 相方選びに戻った={title.picker.panel.activeSelf} NEW={Shelf().mark.activeSelf}");
            yield return Shot(Path.Combine(dir, "story_picker_new.png"), 1080, 1920);

            // 全部のお話を、本だなから順に読む
            for (int i = 0; i < 3; i++) Progress.Save($"bond_{i}", 80);
            yield return Click("StoryShelfButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "story_shelf1.png"), 1179, 2556);
            for (int i = 0; i <= Stories.Final; i++) // チョコの箱のお話は、CheckChoco で読む
            {
                if (!Stories.IsOpen(i)) Debug.LogError($"[Playtest] お話が進まない: {i} が開いていない");
                yield return Click($"Story{i}");
                bool wet = Stories.All[i].scene == "Street";
                yield return new WaitForSeconds(0.3f);
                if (SoundPlayer.Raining != wet) Debug.LogError($"[Playtest] 雨の音がおかしい: {i}");
                yield return ReadThrough(dir, $"story{i}");
                Closed($"お話 {i} → 本だな", !PartnerMode.Instance.book.panel.activeSelf && Shelf().panel.activeSelf && Shelf().card.gameObject.activeSelf && Stories.IsRead(i));
                yield return new WaitForSeconds(1f);
                if (i == Stories.Final - 1) yield return Shot(Path.Combine(dir, "story_shelf2.png"), 1080, 1920);
            }
            yield return Shot(Path.Combine(dir, "story_shelf_ipad.png"), 1536, 2048);
            Debug.Log($"[Playtest] お話: 全部読んだ={!Stories.News} NEW が消えた={!Shelf().mark.activeSelf && !title.picker.fresh.activeSelf} 音={SoundPlayer.StoryCount}回");
            yield return Click("StoryShelfClose");
            yield return Frames(3);
            yield return Click("PartnerClose");
            yield return Frames(3);
            Clear();
            Stories.Announce = false;
        }

        // お店: 星が足りないと開かない → クリアで開いてお知らせ → 選ぶと背景が変わり、次に起動してもそのまま
        private static IEnumerator CheckShops(string dir)
        {
            static void Stars(int total) // 合計がこの数になるように、1 面から 3 つずつ
            {
                for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", Mathf.Clamp(total - (i - 1) * 3, 0, 3));
            }
            static string Look()
            {
                var block = new MaterialPropertyBlock();
                ShopTime.Instance.backdrop.GetPropertyBlock(block);
                string room = block.GetTexture("_MainTex").name;
                ShopTime.Instance.clothTile.GetPropertyBlock(block);
                return $"{room}/{block.GetTexture("_MainTex").name}";
            }
            Progress.Save("star_total", Progress.Load("gifts") * Items.StarsPerGift); // ここで増やす星では、プレゼントを開けない
            Progress.Save("shop", 0);
            Progress.Save("shop_seen", 0);
            Progress.Save("howto_done", 0);
            Stars(0);
            Shops.Announce = true;
            StageFlow.Instance.ToTitle();
            yield return Frames(150);
            Debug.Log($"[Playtest] おみせ: はじめての人には出さない={!FindFirstObjectByType<TitleView>().shopButton.activeSelf}");
            yield return Shot(Path.Combine(dir, "shop_first.png"), 1080, 1920);
            Progress.Save("howto_done", 1);
            Stars(12);
            StageFlow.Instance.ToTitle();
            yield return Frames(150);
            var shops = StageFlow.Instance.shops;
            Debug.Log($"[Playtest] おみせ: 星12 札={shops.mark.activeSelf} {shops.markText.text}（あと3） 勝手に開かない={!shops.panel.activeSelf}");
            yield return Shot(Path.Combine(dir, "shop_title.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "shop_title_iphone.png"), 1179, 2556);
            yield return Click("TitleShopButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "shop_locked.png"), 1080, 1920);
            yield return Click("Shop2");
            yield return Frames(30);
            Debug.Log($"[Playtest] おみせ: 開いていないお店は選べない={Shops.Current == 0 && shops.panel.activeSelf} ことば={shops.note.text}");
            yield return Click("ShopClose");
            yield return Frames(3);
            Closed("おみせ → タイトル", !shops.panel.activeSelf && StageFlow.Current == StageFlow.Title);

            // ステージをクリアして 15 こに届くと、結果の画面で開く
            StageFlow.Instance.Play(5);
            yield return Frames(40);
            yield return Click("StartButton");
            GameManager.Instance.End(true, Words.Clear);
            shops = StageFlow.Instance.shops;
            for (int f = 0; f < 1500 && !shops.panel.activeSelf; f++) yield return null;
            bool hidden = shops.cards[1].locked.gameObject.activeSelf;
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "shop_open0.png"), 1080, 1920);
            for (int f = 0; f < 200 && shops.cards[1].locked.gameObject.activeSelf; f++) yield return null;
            yield return Frames(14);
            yield return Shot(Path.Combine(dir, "shop_open1.png"), 1080, 1920);
            yield return Frames(60);
            yield return Shot(Path.Combine(dir, "shop_open2.png"), 1179, 2556);
            Debug.Log($"[Playtest] おみせ: 星{Progress.TotalStars} クリアで開いた={shops.panel.activeSelf} はじめは かぎつき={hidden} かぎが外れた={!shops.cards[1].locked.gameObject.activeSelf} ことば={shops.note.text.Replace("\n", "")} お知らせずみ={Shops.Seen}");
            string old = Look();
            yield return Click("Shop1");
            yield return Frames(52);
            yield return Shot(Path.Combine(dir, "shop_change0.png"), 1080, 1920);
            yield return Frames(90);
            yield return Shot(Path.Combine(dir, "shop_change1.png"), 1080, 1920);
            Debug.Log($"[Playtest] おみせ: 選んだ={Shops.Current} 閉じた={!shops.panel.activeSelf} 結果の画面に戻る={StageFlow.Instance.resultPanel.activeSelf} 絵 {old} → {Look()}");
            yield return Click("ResultClose");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "shop_select.png"), 1080, 1920);
            Debug.Log($"[Playtest] おみせ: 選択の画面でも同じお店={Look()}");

            // タイトルから移る。同じお店を押しても閉じない
            StageFlow.Instance.ToTitle();
            yield return Frames(150);
            shops = StageFlow.Instance.shops;
            yield return Click("TitleShopButton");
            yield return Frames(30);
            yield return Click("Shop1");
            yield return Frames(20);
            bool stay = shops.panel.activeSelf && Shops.Current == 1;
            yield return Click("Shop0");
            yield return Frames(66);
            yield return Shot(Path.Combine(dir, "shop_move0.png"), 1179, 2556);
            yield return Frames(120);
            Debug.Log($"[Playtest] おみせ: 同じお店を押しても閉じない={stay} タイトルから移った={Shops.Current == 0 && !shops.panel.activeSelf} 絵={Look()} 日よけ={FindFirstObjectByType<TitleView>().awningArt.sprite.name}");

            // 前から遊んでいる人: 星が足りていれば、タイトルでまとめてお知らせ。途中で閉じても、もう出ない
            Stars(112);
            Progress.Save("shop_seen", 0);
            StageFlow.Instance.ToTitle();
            yield return Frames(20);
            shops = StageFlow.Instance.shops;
            Debug.Log($"[Playtest] おみせ: 札={shops.markText.text}");
            for (int f = 0; f < 600 && !shops.panel.activeSelf; f++) yield return null;
            yield return Frames(400);
            yield return Shot(Path.Combine(dir, "shop_all.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "shop_all_iphone.png"), 1179, 2556);
            yield return Shot(Path.Combine(dir, "shop_all_ipad.png"), 1536, 2048);
            Debug.Log($"[Playtest] おみせ: 自分で開いた={shops.panel.activeSelf} 全部開いた={shops.cards.Where((c, i) => !Shops.All[i].box).All(c => !c.locked.gameObject.activeSelf)} 札が消えた={!shops.mark.activeSelf}");
            yield return Click("ShopClose");
            yield return Frames(200);
            Debug.Log($"[Playtest] おみせ: もう出ない={!shops.panel.activeSelf}");
            Progress.Save("shop_seen", 1);
            StageFlow.Instance.ToTitle();
            shops = null;
            for (int f = 0; f < 600 && !(shops != null && shops.panel.activeSelf); f++)
            {
                yield return null;
                shops = StageFlow.Instance.shops;
            }
            yield return Frames(20);
            yield return Click("ShopClose"); // かぎが外れる前に閉じる
            yield return Frames(20);
            yield return Click("TitleShopButton");
            yield return Frames(20);
            Debug.Log($"[Playtest] おみせ: 途中で閉じても開いている={shops.cards.Where((c, i) => !Shops.All[i].box).All(c => !c.locked.gameObject.activeSelf)} お知らせずみ={Shops.Seen}");
            yield return Click("ShopClose");
            Shops.Announce = false;

            // すべてのお店 × 時間（チョコの箱のお店も、開いたことにする）
            Valentine.Shown = Valentine.Cells;
            for (int shop = 0; shop < Shops.All.Length; shop++)
            {
                Shops.Current = shop;
                for (int t = 0; t < 3; t++)
                {
                    ShopTime.Forced = t;
                    StageFlow.Instance.ToTitle();
                    yield return Frames(170);
                    yield return Shot(Path.Combine(dir, $"shop{shop}{t}_title.png"), 1179, 2556);
                    ShopTime.Forced = -1;
                    StageFlow.Instance.Play(5 + t * 10);
                    yield return Frames(40);
                    yield return Click("StartButton");
                    for (int k = 1; k <= 7; k++)
                    {
                        SweetData d = MergeSystem.Instance.tiers[k - 1];
                        float x = (k % 3 - 1) * 1.1f, z = 6.4f - k * 0.75f;
                        Instantiate(d.prefab, new Vector3(x, InputHandler.SurfaceY(z) + d.radius, z), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
                    }
                    yield return Frames(100);
                    yield return Shot(Path.Combine(dir, $"shop{shop}{t}_play.png"), 1080, 1920);
                    if (t == 0) yield return Shot(Path.Combine(dir, $"shop{shop}{t}_ipad.png"), 1536, 2048);
                    Debug.Log($"[Playtest] おみせ {Shops.All[shop].name} 時間={ShopTime.Instance.Now} 絵={Look()}");
                    if (Shops.All[shop].air is not (Shops.Air.Leaf or Shops.Air.Snow)) continue;
                    bool snow = Shops.All[shop].air == Shops.Air.Snow;
                    StageFlow.Instance.Play(snow ? 44 : 34); // はちみつが森のクロスの上で、お皿が雪のクロスの上で、見えるか
                    yield return Frames(40);
                    yield return Click("StartButton");
                    yield return Frames(200);
                    yield return Shot(Path.Combine(dir, $"{(snow ? "plate_snow" : "honey_forest")}{t}.png"), 1080, 1920);
                }
            }
            // エンドレスでは、同じお店のまま時間が進む
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            string begin = Look();
            for (int i = 0; i < ShopTime.ThrowsPerTime; i++) StageFlow.Instance.OnThrown();
            yield return Frames(400);
            Debug.Log($"[Playtest] おみせ: エンドレスの時間 {begin} → {Look()}");
            Stars(20); // 星の記録が足りなければ、はじめのお店に戻る
            StageFlow.Instance.ToTitle();
            yield return Frames(20);
            Debug.Log($"[Playtest] おみせ: 星20 で お城は開いていない → {Look()}");
            Shops.Current = 0;
            Valentine.Shown = 0;
        }

        // ステージ選択のページ: 星が足りないうちは開かない → 足りると開いて、自動でそのページになる
        // お店の時間: ステージは 10 面ごと、エンドレスは投げた数で、背景とクロスが変わる
        private static IEnumerator CheckTime(string dir)
        {
            foreach (int stage in new[] { 5, 15, 25 })
            {
                StageFlow.Instance.Play(stage);
                yield return Frames(40);
                yield return Click("StartButton");
                yield return Frames(20);
                for (int t = 1; t <= 7; t++)
                {
                    SweetData d = MergeSystem.Instance.tiers[t - 1];
                    float x = (t % 3 - 1) * 1.1f, z = 6.4f - t * 0.75f;
                    Instantiate(d.prefab, new Vector3(x, InputHandler.SurfaceY(z) + d.radius, z), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
                }
                yield return Frames(12);
                yield return Shot(Path.Combine(dir, $"time_{stage}.png"), 1080, 1920);
                yield return Shot(Path.Combine(dir, $"time_{stage}_iphone.png"), 1179, 2556);
                Debug.Log($"[Playtest] お店の時間: ステージ {stage} = {FindFirstObjectByType<ShopTime>().Now}（0 昼、1 夕方、2 夜）");
            }
            foreach (int t in new[] { 1, 2 })
            {
                ShopTime.Forced = t;
                StageFlow.Instance.ToTitle();
                yield return Frames(150);
                yield return Shot(Path.Combine(dir, $"time_title{t}.png"), 1179, 2556);
                StageFlow.Instance.ToSelect();
                yield return Frames(60);
                yield return Shot(Path.Combine(dir, $"time_select{t}.png"), 1179, 2556);
            }
            ShopTime.Forced = -1;
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            var time = FindFirstObjectByType<ShopTime>();
            var seen = new System.Collections.Generic.List<int> { time.Now };
            for (int i = 0; i < ShopTime.ThrowsPerTime * 3; i++)
            {
                StageFlow.Instance.OnThrown();
                if (i % ShopTime.ThrowsPerTime != ShopTime.ThrowsPerTime - 1) continue;
                yield return Frames(150);
                yield return Shot(Path.Combine(dir, $"time_fade{seen.Count}.png"), 1080, 1920);
                yield return Frames(200);
                seen.Add(time.Now);
            }
            foreach (float x in new[] { 0f, 1.9f }) // まん中 = ケーキに当たる、端 = 当たらない
            {
                int hits = BackCake.HitCount;
                SweetData d = MergeSystem.Instance.tiers[3];
                var sweet = Instantiate(d.prefab, new Vector3(x, InputHandler.SurfaceY(6f) + d.radius, 6f), Quaternion.identity).GetComponent<SweetController>();
                sweet.OnLaunched();
                sweet.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 6f;
                for (int f = 0; f < 60 && BackCake.HitCount == hits; f++) yield return null;
                for (int n = 0; n < 4 && x == 0f; n++)
                {
                    yield return Frames(3);
                    yield return Shot(Path.Combine(dir, $"time_hit{n}.png"), 1080, 1920);
                }
                Debug.Log($"[Playtest] 奥のケーキ: x={x} に投げる → 当たった={BackCake.HitCount - hits}");
            }
            Debug.Log($"[Playtest] エンドレスの時間: {string.Join(" → ", seen)}（0 → 1 → 2 → 0） 時刻: 9時={ShopTime.ByClock(9)} 17時={ShopTime.ByClock(17)} 21時={ShopTime.ByClock(21)} 3時={ShopTime.ByClock(3)}");
        }

        // 日替わりの「今日のおやつ」と、ログインスタンプ
        private static IEnumerator CheckDaily(string dir)
        {
            const int day = 1092; // 2026-12-28（月）
            static int N(Items.Kind k) => Items.Count(k);
            static string Have() => $"{N(Items.Kind.Rainbow)}/{N(Items.Kind.Paw)}/{N(Items.Kind.Swap)}";
            Progress.Save("howto_done", 0);
            for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", 0);
            Progress.Save("stamps", 0);
            Progress.Save("stamp_day", -1);
            foreach (Items.Kind k in Enum.GetValues(typeof(Items.Kind))) Progress.Save($"item_{k}", 0);
            DailyMenu.Forced = day;
            StageFlow.Instance.ToTitle();
            yield return Frames(260);
            var title = FindFirstObjectByType<TitleView>();
            yield return Shot(Path.Combine(dir, "daily_first.png"), 1080, 1920);
            Debug.Log($"[Playtest] 日替わり: はじめての人には出さない={!title.daily.gameObject.activeSelf && !title.stampButton.activeSelf && !title.stamps.panel.activeSelf}");
            Progress.Save("howto_done", 1);

            for (int d = 0; d < 8; d++) // 毎日来る。4 日めは 1 日休む
            {
                DailyMenu.Forced = day + d + (d >= 3 ? 1 : 0);
                StageFlow.Instance.ToTitle();
                string before = Have();
                for (int f = 0; f < 200 && !(title != null && title.stamps.panel.activeSelf); f++)
                {
                    yield return null;
                    title = FindFirstObjectByType<TitleView>();
                }
                bool opened = title.stamps.panel.activeSelf, hidden = !title.stamps.ok.activeSelf;
                if (d is 0 or 6)
                    for (int n = 0; n < 6; n++)
                    {
                        yield return Frames(n == 0 ? 40 : 18);
                        yield return Shot(Path.Combine(dir, $"stamp{d}_{n}.png"), 1080, 1920);
                    }
                yield return Frames(150);
                if (d == 0) yield return Shot(Path.Combine(dir, "stamp_done_iphone.png"), 1179, 2556);
                if (d == 7) yield return Shot(Path.Combine(dir, "stamp_new.png"), 1080, 1920);
                int marks = title.stamps.cells.Count(c => c.stamp.gameObject.activeSelf);
                Debug.Log($"[Playtest] スタンプ {d + 1}日め: 自分で開いた={opened} 押し終わるまで OK を出さない={hidden} 押した数={marks} 通算={StampCard.Count} アイテム（にじいろ/パンチ/いれかえ） {before} → {Have()} ことば={title.stamps.note.text}");
                yield return Click("StampOkButton");
                yield return Frames(3);
                Closed("スタンプカード → タイトル", !title.stamps.panel.activeSelf && StageFlow.Current == StageFlow.Title);
            }
            string had = Have();
            StageFlow.Instance.ToTitle();
            yield return Frames(260);
            title = FindFirstObjectByType<TitleView>();
            bool quiet = !title.stamps.panel.activeSelf;
            yield return Click("TitleStampButton");
            yield return Frames(40);
            Debug.Log($"[Playtest] スタンプ 同じ日の 2 回目: 自分では開かない={quiet} ボタンで開く={title.stamps.panel.activeSelf} 増えない={had == Have()} 押した数={title.stamps.cells.Count(c => c.stamp.gameObject.activeSelf)}");
            yield return Click("StampClose");

            // 途中で閉じても、もらえている
            DailyMenu.Forced = day + 20;
            for (int f = 0; f < 400 && !title.stamps.panel.activeSelf; f++) yield return null;
            yield return Frames(20);
            yield return Click("StampClose");
            yield return Frames(5);
            Debug.Log($"[Playtest] スタンプ 開いたまま日付が変わった → 途中で閉じた: 通算={StampCard.Count} アイテム {had} → {Have()}");

            // 今日のおやつ
            DailyMenu.Forced = day;
            Progress.Save("stamp_day", day);
            Progress.Save("daily_done", -1);
            StageFlow.Instance.ToTitle();
            yield return Frames(120);
            title = FindFirstObjectByType<TitleView>();
            yield return Shot(Path.Combine(dir, "daily_title.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "daily_title_iphone.png"), 1179, 2556);
            yield return Shot(Path.Combine(dir, "daily_title_ipad.png"), 1536, 2048);
            yield return Click("TitleDailyButton");
            yield return Frames(60);
            var flow = StageFlow.Instance;
            Debug.Log($"[Playtest] 日替わり: 説明={flow.introPanel.activeSelf} 題={flow.introTitle.text} お知らせ={flow.introNote.text}");
            yield return Shot(Path.Combine(dir, "daily_intro.png"), 1080, 1920);
            yield return Click("IntroClose");
            yield return Frames(20);
            Closed("日替わりの説明 → タイトル", StageFlow.Current == StageFlow.Title);
            foreach (bool first in new[] { true, false })
            {
                yield return Click("TitleDailyButton");
                yield return Frames(50);
                yield return Click("StartButton");
                yield return Frames(20);
                flow = StageFlow.Instance;
                if (first) yield return Shot(Path.Combine(dir, "daily_play.png"), 1080, 1920);
                DailyMenu.Forced = day + 1; // 遊んでいる途中で日付が変わっても、始めた日のまま
                string stock = Have();
                foreach (var (tier, count) in StageFlow.Stage.orders)
                    for (int n = 0; n < count; n++)
                    {
                        yield return Pair(tier - 1);
                        yield return Frames(100);
                    }
                for (int f = 0; f < 700 && !flow.items.giftOk.activeInHierarchy; f++)
                {
                    yield return null;
                    if (f == 330) yield return Shot(Path.Combine(dir, $"daily_result{(first ? 0 : 1)}.png"), 1080, 1920);
                }
                bool gift = flow.items.giftOk.activeInHierarchy;
                if (gift) yield return Click("GiftOkButton");
                yield return Frames(10);
                Debug.Log($"[Playtest] 日替わり {(first ? "1 回目" : "2 回目")}: クリア={GameManager.Instance.Cleared} プレゼント={gift} アイテム {stock} → {Have()} もらった日={DailyMenu.Cleared(day)} あしたの分は残っている={!DailyMenu.Cleared(day + 1)} 予告={flow.resultBoxTitle.text} ボタン={flow.resultMenuLabel.text} 次へ={flow.nextButton.activeSelf}");
                DailyMenu.Forced = day;
                yield return Click("ResultStagesButton");
                yield return Frames(90);
                title = FindFirstObjectByType<TitleView>();
                Closed("日替わりの結果 → タイトル", StageFlow.Current == StageFlow.Title);
                Debug.Log($"[Playtest] 日替わり: 札にチェック={title.daily.check.activeSelf && !title.daily.gift.gameObject.activeSelf}");
            }
            yield return Shot(Path.Combine(dir, "daily_title_done.png"), 1080, 1920);

            // 28 日ぶんと記念日が、すべて始められること
            for (int d = 0; d < DailyMenu.All.Length + 10; d++)
            {
                int[] holidays = { 1090, 1096, 1134, 1135, 1136, 1137, 1138, 1139, 1140, 1148 }; // クリスマスのあと・お正月・チョコ週間の 7 日（最後がバレンタイン）・猫の日
                DailyMenu.Forced = d < DailyMenu.All.Length ? 1176 + d : holidays[d - DailyMenu.All.Length];
                StageFlow.Instance.PlayDaily();
                yield return Frames(45);
                flow = StageFlow.Instance;
                yield return Shot(Path.Combine(dir, $"daily_menu{d:00}.png"), 540, 960);
                yield return Click("StartButton");
                yield return Frames(20);
                yield return Shot(Path.Combine(dir, $"daily_stage{d:00}.png"), 540, 960);
                var spawner = FindFirstObjectByType<SweetSpawner>();
                Debug.Log($"[Playtest] 日替わり {d}: {DailyMenu.Name(DailyMenu.Forced)} 注文={string.Join(" ", StageFlow.Stage.orders.Select(o => $"{o.tier}×{o.count}"))} 投げる数={flow.ThrowsLeft} 手元={(spawner.Current != null ? spawner.Current.data.tier : -1)} 箱={GiftBox.Boxes.Count}");
            }
            DailyMenu.Forced = -1;
            StageFlow.Instance.ToTitle();
            yield return Frames(30);
        }

        // 猫をなでる: 大きな猫がいる画面で、なでると喜ぶ。触っただけでも、にこっとする
        private static IEnumerator CheckPet(string dir)
        {
            Progress.Save("howto_done", 1);
            foreach (var (name, open) in new (string, Action)[]
                     {
                         ("intro", () => StageFlow.Instance.Play(17)), ("title", () => StageFlow.Instance.ToTitle()), ("select", () => StageFlow.Instance.ToSelect()),
                         ("pick", () => { TitleView.ChoosePartner = true; StageFlow.Instance.ToTitle(); }),
                     })
            {
                open();
                yield return Frames(90);
                var pets = FindObjectsByType<CatPet>(FindObjectsSortMode.None).Where(p => p.isActiveAndEnabled && (name != "pick" || p.transform.parent.name.StartsWith("Partner"))).ToArray();
                CatPet pet = pets.OrderBy(p => p.transform.position.x).First();
                Camera cam = Camera.main;
                var canvas = GameObject.Find("HUD").GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                yield return null;
                cam.Render();
                yield return null;
                var events = UnityEngine.EventSystems.EventSystem.current;
                RectTransform body = pet.GetComponent<CatView>().art.rectTransform;
                Vector2 At(float x) => RectTransformUtility.WorldToScreenPoint(cam, body.TransformPoint(body.rect.center + new Vector2(x * body.rect.width * 0.3f, 0f)));
                var data = new UnityEngine.EventSystems.PointerEventData(events) { position = At(0f), eligibleForClick = true };
                var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().Raycast(data, hits);
                bool reach = hits.Count > 0 && hits[0].gameObject == body.gameObject;
                foreach (var p in pets)
                {
                    RectTransform art = p.GetComponent<CatView>().art.rectTransform;
                    var over = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().Raycast(new UnityEngine.EventSystems.PointerEventData(events) { position = RectTransformUtility.WorldToScreenPoint(cam, art.TransformPoint(art.rect.center)) }, over);
                    Debug.Log($"[Playtest] なでる {name}: {p.transform.parent.name}/{p.name} 上にあるもの={(over.Count == 0 ? "なし" : over[0].gameObject == art.gameObject ? "この猫" : over[0].gameObject.name)}");
                }
                data.pointerPressRaycast = data.pointerCurrentRaycast = hits.Count > 0 ? hits[0] : default;
                int hearts = CatPet.HeartCount, joys = CatPet.JoyCount, shakes = Haptics.Count;
                var target = pet.gameObject;
                // 触っただけ
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, data, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, data, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
                int tap = CatPet.HeartCount - hearts;
                yield return Frames(70);
                hearts = CatPet.HeartCount;
                // 左右に 3 秒なでる
                data.eligibleForClick = true;
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, data, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
                bool purr = false;
                for (int f = 0; f < 180; f++)
                {
                    Vector2 to = At(Mathf.Sin(f * 0.13f));
                    data.delta = to - data.position;
                    data.position = to;
                    UnityEngine.EventSystems.ExecuteEvents.Execute(target, data, UnityEngine.EventSystems.ExecuteEvents.dragHandler);
                    yield return null;
                    purr |= SoundPlayer.Purring;
                    if (f is 60 or 110) yield return Shot(Path.Combine(dir, $"pet_{name}{f}.png"), 1080, 1920);
                }
                bool click = data.eligibleForClick;
                UnityEngine.EventSystems.ExecuteEvents.Execute(target, data, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
                yield return Frames(70);
                Debug.Log($"[Playtest] なでる {name}: 猫={pets.Length} 指が届く={reach} 触っただけのハート={tap} なでたハート={CatPet.HeartCount - hearts} とびはねた={CatPet.JoyCount - joys} 振動={Haptics.Count - shakes} ごろごろ={purr} → 止まった={!SoundPlayer.Purring} なでたあとボタンを押さない={!click}");
            }
        }

        // パートナーモード: タイトル → 相方を選ぶ → 届ける・間に合わない・もうカウンターにある → 結果（仲良し・プレゼント）→ また選ぶ
        private static IEnumerator CheckPartner(string dir)
        {
            Progress.Save("howto_done", 0);
            for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", 0);
            StageFlow.Instance.ToTitle();
            yield return Frames(120);
            var title = FindFirstObjectByType<TitleView>();
            yield return Shot(Path.Combine(dir, "partner_first.png"), 1179, 2556);
            Debug.Log($"[Playtest] おねだり: はじめての人には出さない={!title.partnerButton.gameObject.activeSelf}");
            Progress.Save("howto_done", 1);
            StageFlow.Instance.ToTitle();
            yield return Frames(120);
            title = FindFirstObjectByType<TitleView>();
            yield return Shot(Path.Combine(dir, "partner_title.png"), 1179, 2556);
            yield return Shot(Path.Combine(dir, "partner_title169.png"), 1080, 1920);
            bool fresh = title.picker.fresh.activeSelf;
            yield return Click("TitlePartnerButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "partner_pick.png"), 1080, 1920);
            yield return Click("PartnerClose");
            yield return Frames(3);
            Debug.Log($"[Playtest] おねだり: 閉じた={!title.picker.panel.activeSelf} NEW が消えた={fresh && !title.picker.fresh.activeSelf}");

            foreach (int cat in new[] { 0, 1, 2 })
            {
                if (StageFlow.Current != StageFlow.Title)
                {
                    StageFlow.Instance.ToTitle();
                    yield return Frames(40);
                }
                yield return Click("TitlePartnerButton");
                yield return Frames(30);
                Progress.Save($"bond_{cat}", cat == 0 ? 3 : 0);
                Progress.Save($"bond_new_{cat}", 0);
                yield return Click($"Partner{cat}");
                yield return Frames(50);
                var mode = PartnerMode.Instance;
                var spawner = FindFirstObjectByType<SweetSpawner>();
                Debug.Log($"[Playtest] おねだり {Stages.CatNames[cat]}: ほしい={mode.Want} 待つ数={mode.Patience} いれかえ={spawner.swaps} 手元={(spawner.Current != null ? spawner.Current.data.tier : -1)} 袋={string.Join(",", mode.Bag)}");
                yield return Shot(Path.Combine(dir, $"partner_start{cat}.png"), 1080, 1920);
                if (cat == 0) yield return Shot(Path.Combine(dir, "partner_start_iphone.png"), 1179, 2556);
                for (int n = 0; n < (cat == 0 ? 6 : 4); n++) // 合成して届ける
                {
                    int want = mode.Want, served = mode.Served;
                    yield return Pair(want - 1, 0f, 4.4f);
                    if (n == 0 && cat == 0)
                        for (int k = 0; k < 6; k++)
                        {
                            yield return Frames(k == 0 ? 30 : 18);
                            yield return Shot(Path.Combine(dir, $"partner_eat{k}.png"), 1080, 1920);
                        }
                    for (int f = 0; f < 600 && !(mode.Asking && mode.Served > served); f++) yield return null;
                    yield return Frames(20);
                    if (mode.Served != served + 1 || mode.Want == want) Debug.LogError($"[Playtest] おねだりが進まない: ほしい {want} → {mode.Want} 届けた数 {served} → {mode.Served}");
                }
                Debug.Log($"[Playtest] おねだり {Stages.CatNames[cat]}: 届けた数={mode.Served} NEXT={spawner.NextData.tier}（クッキーは 4 こめで 0 = にじいろ） お店の時間={FindFirstObjectByType<ShopTime>().Now}");
                if (cat == 2) yield return Shot(Path.Combine(dir, "partner_rainbow.png"), 1080, 1920);
                if (cat == 1) // もうカウンターにあるお菓子は、もっていく
                {
                    int served = mode.Served;
                    SweetData d = MergeSystem.Instance.tiers[mode.Want - 1];
                    Instantiate(d.prefab, new Vector3(1f, InputHandler.SurfaceY(4f) + d.radius, 4f), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
                    yield return Frames(110);
                    Debug.Log($"[Playtest] おねだり: カウンターにあったものを もっていく={mode.Served == served + 1}");
                    for (int f = 0; f < 400 && !mode.Asking; f++) yield return null;
                }
                // 待ちくたびれる
                int hearts = mode.Hearts;
                for (int miss = 0; miss < 6 && !GameManager.Instance.IsGameOver; miss++)
                {
                    while (mode.Patience > 0)
                    {
                        if (miss == 0 && mode.Patience == 2 && cat == 0) yield return Shot(Path.Combine(dir, "partner_hurry.png"), 1080, 1920);
                        StageFlow.Instance.OnThrown();
                    }
                    bool blocked = !StageFlow.Instance.CanSpawn;
                    for (int f = 0; f < 300 && mode.Asking; f++) yield return null;
                    yield return Frames(25);
                    if (miss == 0 && cat == 0) yield return Shot(Path.Combine(dir, "partner_miss.png"), 1080, 1920);
                    Debug.Log($"[Playtest] おねだり: 間に合わない → ハート {hearts} → {mode.Hearts} 待つ間は投げられない={blocked}");
                    hearts = mode.Hearts;
                    for (int f = 0; f < 300 && !mode.Asking && !GameManager.Instance.IsGameOver; f++) yield return null;
                    if (miss == 0 && cat == 0) // 5 こ届けるごとに、ハートが 1 つもどる
                    {
                        while (mode.Served % 5 != 0)
                        {
                            int served = mode.Served;
                            yield return Pair(mode.Want - 1, 0f, 4.4f);
                            for (int f = 0; f < 700 && !(mode.Asking && mode.Served > served); f++) yield return null;
                        }
                        Debug.Log($"[Playtest] おねだり: {mode.Served} こ届けた → ハート {hearts} → {mode.Hearts}");
                        hearts = mode.Hearts;
                        yield return Shot(Path.Combine(dir, "partner_night.png"), 1080, 1920);
                    }
                }
                for (int f = 0; f < 400 && !StageFlow.Instance.resultPanel.activeSelf; f++) yield return null;
                yield return Frames(70);
                yield return Shot(Path.Combine(dir, $"partner_result{cat}a.png"), 1080, 1920);
                for (int f = 0; f < 400 && !StageFlow.Instance.items.giftOk.activeInHierarchy; f++) yield return null;
                if (StageFlow.Instance.items.giftOk.activeInHierarchy)
                {
                    yield return Shot(Path.Combine(dir, $"partner_gift{cat}.png"), 1080, 1920);
                    yield return Click("GiftOkButton");
                    yield return Frames(80);
                }
                yield return Shot(Path.Combine(dir, $"partner_result{cat}.png"), 1080, 1920);
                yield return Shot(Path.Combine(dir, $"partner_result{cat}_iphone.png"), 1179, 2556);
                var flow = StageFlow.Instance;
                Debug.Log($"[Playtest] おねだりの結果: {flow.resultTitle.text} {flow.resultScore.text} {flow.resultInfo.text} / {flow.resultBoxTitle.text} {flow.resultBoxName.text} 仲良し={PartnerMode.Bond(cat)} 最高={PartnerMode.Best} メニュー={flow.resultMenuLabel.text}");
                yield return Click("ResultStagesButton");
                yield return Frames(60);
                title = FindFirstObjectByType<TitleView>();
                Debug.Log($"[Playtest] おねだり: 結果 → 相方選び={StageFlow.Current == StageFlow.Title && title.picker.panel.activeSelf}");
                yield return Shot(Path.Combine(dir, $"partner_again{cat}.png"), 1179, 2556);
                yield return Click("PartnerClose");
                yield return Frames(3);
            }
            // ポーズ画面のボタン
            StageFlow.Instance.PlayPartner(1);
            yield return Frames(40);
            yield return Click("PauseButton");
            yield return Frames(2);
            yield return Shot(Path.Combine(dir, "partner_pause.png"), 1080, 1920);
            yield return Click("StagesButton");
            yield return Frames(30);
            Debug.Log($"[Playtest] おねだり: ポーズ → 相方選び={StageFlow.Current == StageFlow.Title && FindFirstObjectByType<TitleView>().picker.panel.activeSelf}");

            // 途中でアプリを閉じても、届けた分は残る。次に「おしまいに する」で結果を出すと、まとめてお祝いする
            Progress.Save("bond_1", 3);
            Progress.Save("bond_new_1", 0);
            for (int round = 0; round < 2; round++)
            {
                StageFlow.Instance.PlayPartner(1);
                yield return Frames(50);
                var mode = PartnerMode.Instance;
                yield return Pair(mode.Want - 1, 0f, 4.4f);
                for (int f = 0; f < 600 && !(mode.Asking && mode.Served > 0); f++) yield return null;
                Debug.Log($"[Playtest] おねだり: 届けたらすぐ仲良しがふえる={PartnerMode.Bond(1) == 4 + round} まだお祝いしていない数={Progress.Load("bond_new_1")}（{round + 1}）");
            }
            yield return Click("PauseButton");
            yield return Frames(2);
            yield return Shot(Path.Combine(dir, "partner_stop.png"), 1080, 1920);
            yield return Click("StagesButton");
            var end = StageFlow.Instance;
            for (int f = 0; f < 400 && !end.resultPanel.activeSelf; f++) yield return null;
            bool shown = end.resultPanel.activeSelf && !PauseMenu.IsPaused;
            for (int f = 0; f < 900 && !end.items.giftOk.activeInHierarchy; f++) yield return null;
            Debug.Log($"[Playtest] おねだり: おしまいに する → 結果={shown} プレゼント={end.items.giftOk.activeInHierarchy} お祝いしていない数={Progress.Load("bond_new_1")}（0）");
            yield return Click("GiftOkButton");
            yield return Frames(80);
            yield return Shot(Path.Combine(dir, "partner_stop_result.png"), 1080, 1920);
        }

        // エンドレスの新しいルール: ホールケーキ（ティア 10）が奥のケーキに触れるとパーティー。端や、ステージでは起きない
        private static IEnumerator CheckTouch(string dir)
        {
            foreach (var (stage, tier, name) in new[] { (StageFlow.Endless, 10, "エンドレスでホールケーキ"), (StageFlow.Endless, 9, "エンドレスで 1 つ小さいケーキ"), (30, 10, "ステージでホールケーキ") })
            {
                StageFlow.Instance.Play(stage);
                yield return Frames(40);
                if (stage > 0) yield return Click("StartButton");
                foreach (var box in GiftBox.Boxes.ToArray()) Destroy(box.gameObject);
                foreach (var toy in Obstacle.All.ToArray()) Destroy(toy.gameObject);
                yield return Frames(5);
                int before = MergeSystem.Finales;
                SweetData d = MergeSystem.Instance.tiers[tier - 1];
                var cake = Instantiate(d.prefab, new Vector3(0.2f, InputHandler.SurfaceY(5f) + d.radius, 5f), Quaternion.identity).GetComponent<SweetController>();
                cake.OnLaunched();
                cake.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 4f;
                for (int n = 0; n < 8; n++)
                {
                    yield return Frames(20);
                    if (tier == 10 && stage == 0) yield return Shot(Path.Combine(dir, $"touch{n}.png"), 1080, 1920);
                }
                yield return Frames(120);
                Debug.Log($"[Playtest] 奥のケーキに触れる: {name} → パーティー={MergeSystem.Finales - before}回 得点={GameManager.Instance.Score}");
            }
        }

        // ずかんと振動: 影 → 作ると知らせて絵になる → NEW は 1 度見たら消える。振動は合体のときだけ、大きいほど強く、切れば 0 回
        private static IEnumerator CheckZukan(string dir)
        {
            for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", 0); // はじめて遊ぶ人の状態から
            Progress.Save("gifts", 0);
            for (int t = 0; t <= 11; t++) Progress.Save($"zukan_{t}", 0);
            StageFlow.Instance.ToTitle();
            yield return Frames(140);
            var zukan = FindFirstObjectByType<Zukan>();
            int before = Known();
            bool quiet = !zukan.marks[0].activeSelf;
            yield return Shot(Path.Combine(dir, "zukan_title.png"), 1179, 2556);
            yield return Click("TitleZukanButton");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "zukan_start.png"), 1080, 1920);
            Debug.Log($"[Playtest] ずかん: 開いた={zukan.panel.activeSelf} 最初={before}（クリア済みのステージのぶん） NEW の札なし={quiet == (before == 0)} {zukan.count.text}");
            yield return Click("ZukanOkButton");
            Closed("ずかん → タイトル", !zukan.panel.activeSelf && StageFlow.Current == StageFlow.Title);

            for (int t = 0; t <= 11; t++) Progress.Save($"zukan_{t}", 0);
            Progress.Save("howto_done", 1);
            StageFlow.Instance.Play(StageFlow.Endless);
            yield return Frames(40);
            zukan = FindFirstObjectByType<Zukan>();
            var strengths = new System.Collections.Generic.List<string>();
            foreach (int tier in new[] { 3, 3, 6, 9 })
            {
                int shakes = Haptics.Count, merged = SoundPlayer.MergeCount;
                yield return Pair(tier, 0f, 4f);
                yield return Frames(20);
                for (int f = 0; f < 90 && !zukan.toast.gameObject.activeSelf; f++) yield return null;
                yield return Frames(20);
                bool told = zukan.toast.gameObject.activeSelf;
                if (tier != 3 || strengths.Count == 0) yield return Shot(Path.Combine(dir, $"zukan_toast{tier}.png"), 1179, 2556);
                strengths.Add($"{tier}+{tier}: 合体{SoundPlayer.MergeCount - merged} 振動{Haptics.Count - shakes} 強さ{Haptics.Last:0.00} お知らせ={told}（{zukan.toastName.text}）");
                yield return Frames(150);
                foreach (SweetController sweet in SweetController.All.Where(x => x.Launched).ToArray()) Destroy(sweet.gameObject);
                yield return Frames(4);
            }
            Debug.Log($"[Playtest] 振動とお知らせ: {string.Join(" / ", strengths)} 消えた={!zukan.toast.gameObject.activeSelf}");

            yield return Click("PauseButton");
            yield return Shot(Path.Combine(dir, "zukan_pause.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "zukan_pause_iphone.png"), 1179, 2556);
            bool marked = zukan.marks.All(m => m.activeSelf);
            yield return Click("PauseVibration");
            bool off = !SoundSettings.VibrationOn;
            yield return Click("PauseZukanButton");
            yield return new WaitForSecondsRealtime(0.5f);
            int fresh = zukan.cells.Count(c => c.fresh.activeSelf);
            yield return Shot(Path.Combine(dir, "zukan_some.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "zukan_some_iphone.png"), 1179, 2556);
            yield return Click("ZukanClose");
            Closed("ずかん → ポーズ", PauseMenu.IsPaused && !zukan.panel.activeSelf);
            yield return Click("PauseZukanButton");
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log($"[Playtest] ずかんの NEW: ボタンの札={marked} 1 回目={fresh} 2 回目={zukan.cells.Count(c => c.fresh.activeSelf)} 見たあとのボタンの札={zukan.marks.Any(m => m.activeSelf)} 見つけた数={Known()}");
            FindFirstObjectByType<PauseMenu>().Back();
            yield return Click("ResumeButton");

            int count = Haptics.Count, merges = SoundPlayer.MergeCount;
            yield return Pair(4, 0f, 4f);
            yield return Frames(60);
            Debug.Log($"[Playtest] 振動を切ると: 設定オフ={off} 合体{SoundPlayer.MergeCount - merges} 振動{Haptics.Count - count}（0 のまま）");
            yield return Click("PauseButton");
            yield return Click("PauseVibration");
            Debug.Log($"[Playtest] 振動を戻すと: 設定オン={SoundSettings.VibrationOn} 確かめの振動={Haptics.Count - count}");

            StageFlow.Instance.Play(4); // 注文や猫と重ならないか
            yield return Frames(40);
            yield return Click("StartButton");
            yield return Frames(20);
            yield return Pair(7, 0f, 4f);
            zukan = FindFirstObjectByType<Zukan>();
            for (int f = 0; f < 150 && !zukan.toast.gameObject.activeSelf; f++) yield return null;
            yield return Frames(25);
            yield return Shot(Path.Combine(dir, "zukan_stage.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "zukan_stage_iphone.png"), 1179, 2556);

            // ずかんができる前からの記録（星）だけがある人。あわせて、全部そろったときの見た目
            for (int t = 0; t <= 11; t++) Progress.Save($"zukan_{t}", 0);
            for (int i = 1; i <= 3; i++) Progress.SaveStars(i, 1);
            StageFlow.Instance.ToTitle();
            yield return Frames(20);
            int kept = Known();
            bool calm = !FindFirstObjectByType<Zukan>().marks.Any(m => m.activeSelf);
            for (int t = 0; t <= 11; t++) Progress.Save($"zukan_{t}", 2);
            zukan = FindFirstObjectByType<Zukan>();
            zukan.Open();
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "zukan_all.png"), 1080, 1920);
            Debug.Log($"[Playtest] ずかん: 前から遊んでいる人の最初の数={kept}（NEW は付かない={calm}） 全部そろうと「{zukan.count.text}」");
            zukan.Close();

            static int Known() => Enumerable.Range(0, 12).Count(t => Progress.Load($"zukan_{t}") > 0);
        }

        // お菓子のセット: 開く条件、選び方、エンドレスとタイムアタックだけで使うこと、図鑑のページ
        private static IEnumerator CheckSets(string dir)
        {
            void Must(string what, bool ok)
            {
                Debug.Log($"[Playtest] セット: {what}={ok}");
                if (!ok) Debug.LogError($"[Playtest] お菓子のセットがおかしい: {what}");
            }
            const int wagashi = 1;
            SweetSets.Set set = SweetSets.All[wagashi];
            Progress.Save("howto_done", 1);
            Progress.Save("sweet_set", 0);
            Progress.Save($"set_seen_{set.id}", 0);
            for (int i = 1; i <= Stages.All.Length; i++) Progress.Save($"stars_{i}", i <= 10 ? 3 : 0); // 星 30: 桜の茶屋の手前
            Progress.Save("star_total", Progress.Load("gifts") * Items.StarsPerGift);
            for (int t = 0; t <= 11; t++) Progress.Save($"zukan_{set.id}_{t}", 0);
            StageFlow.Instance.ToSelect();
            yield return Frames(30);
            var modes = StageFlow.Instance.modes;
            Must("開く前は NEW が付かない", !modes.mark.activeSelf);
            yield return Click("FreePlay");
            yield return Frames(30);
            yield return Click("Set1");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "sets_locked.png"), 1080, 1920);
            Must($"開く前は選べない（あと{modes.sets[1].need.text}、{modes.note.text}）", SweetSets.Current == 0 && modes.sets[1].locked.activeSelf && modes.sets[1].need.text == "5");
            StageFlow.Instance.ToTitle();
            yield return Frames(60);
            yield return Click("TitleZukanButton");
            yield return Frames(20);
            yield return Click("ZukanTab1");
            yield return Frames(30);
            var zukan = FindFirstObjectByType<Zukan>();
            yield return Shot(Path.Combine(dir, "sets_zukan_locked.png"), 1080, 1920);
            Must($"図鑑は影だけ見える（{zukan.count.text}）", zukan.cells.All(c => c.label.text == Zukan.Unknown) && zukan.count.text.Contains(Shops.All[set.shop].name));

            Progress.Save("stars_11", 3);
            Progress.Save("stars_12", 3); // 星 36: 桜の茶屋が開く
            Shops.Seen = 1;
            StageFlow.Instance.ToTitle();
            yield return Frames(60);
            var shops = FindFirstObjectByType<ShopPicker>(FindObjectsInactive.Include);
            shops.Open();
            for (int f = 0; f < 420 && !shops.note.text.Contains(set.name); f++) yield return null;
            yield return Frames(20);
            yield return Shot(Path.Combine(dir, "sets_shop.png"), 1080, 1920);
            Must($"お店が開くとお知らせする（{shops.note.text.Replace("\n", "")}）", shops.note.text.Contains(set.name));

            StageFlow.Instance.ToSelect();
            yield return Frames(30);
            modes = StageFlow.Instance.modes;
            Must("開くと NEW が付く", modes.mark.activeSelf);
            yield return Shot(Path.Combine(dir, "sets_select.png"), 1080, 1920);
            yield return Click("FreePlay");
            yield return Frames(30);
            yield return Shot(Path.Combine(dir, "sets_modes.png"), 1080, 1920);
            Must("セットにも NEW が付く", modes.sets[1].fresh.activeSelf && !modes.sets[1].locked.activeSelf && !modes.mark.activeSelf);
            yield return Click("Set1");
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "sets_picked.png"), 1179, 2556);
            Must($"選べる（{modes.note.text}）", SweetSets.Current == wagashi && modes.sets[1].check.activeSelf && !modes.sets[0].check.activeSelf);

            var basic = FindFirstObjectByType<Zukan>().basic;
            yield return Click("Endless");
            yield return Frames(40);
            var tiers = MergeSystem.Instance.tiers;
            var spawner = FindFirstObjectByType<SweetSpawner>();
            Must("エンドレスが和菓子になる", StageFlow.Current == StageFlow.Endless && tiers.All(t => t.set == wagashi) && spawner.Current.data.set == wagashi && spawner.NextData.set == wagashi);
            Must("大きさ・重さ・点数は基本セットと同じ", tiers.Zip(basic, (a, b) => a.tier == b.tier && a.radius == b.radius && a.mass == b.mass && a.scoreOnMerge == b.scoreOnMerge && a.dropWeight == b.dropWeight).All(x => x));
            Must("当たり判定の大きさも同じ", tiers.Zip(basic, (a, b) => a.prefab.transform.localScale == b.prefab.transform.localScale && a.prefab.GetComponent<SphereCollider>().radius == b.prefab.GetComponent<SphereCollider>().radius).All(x => x));
            yield return Shot(Path.Combine(dir, "sets_start.png"), 1179, 2556);

            // 全種類を並べた見た目（大きいものは、2 回に分ける）
            foreach (var (name, places) in new[]
            {
                ("sets_small", new[] { (1, -1.5f, -0.6f), (2, -0.7f, -0.5f), (3, 0.3f, -0.4f), (4, 1.4f, -0.2f), (5, -1.4f, 1.0f), (6, 0.1f, 1.2f), (7, 1.6f, 1.6f), (8, -1.2f, 3.4f), (9, 1.3f, 4.6f) }),
                ("sets_large", new[] { (10, -0.7f, 1.4f), (9, 1.2f, 4.2f), (8, -1.5f, 4.6f), (5, 1.5f, 1.2f), (3, 1.3f, -0.4f), (1, 0.6f, -0.7f) }),
            })
            {
                foreach (SweetController sweet in SweetController.All.Where(x => x.Launched).ToArray()) Destroy(sweet.gameObject);
                yield return null;
                foreach (var (tier, x, z) in places)
                    Instantiate(tiers[tier - 1].prefab, new Vector3(x, InputHandler.SurfaceY(z) + tiers[tier - 1].radius, z), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
                yield return Frames(50);
                yield return Shot(Path.Combine(dir, name + ".png"), 1179, 2556);
            }
            foreach (SweetController sweet in SweetController.All.Where(x => x.Launched).ToArray()) Destroy(sweet.gameObject);
            yield return Frames(4);

            zukan = FindFirstObjectByType<Zukan>();
            Must("手元に出たものは図鑑に載る", Progress.Load($"zukan_{set.id}_{spawner.Current.data.tier}") > 0);
            for (int tier = 1; tier <= 10; tier++)
            {
                bool first = Progress.Load($"zukan_{set.id}_{tier + 1}") == 0;
                yield return Pair(tier, 0f, 4f);
                yield return Frames(10);
                for (int f = 0; f < 120 && first && !zukan.toast.gameObject.activeSelf; f++) yield return null;
                yield return Frames(20);
                if (tier == 6) yield return Shot(Path.Combine(dir, "sets_toast.png"), 1080, 1920);
                if (first && !zukan.toast.gameObject.activeSelf) Must($"{tier + 1} 番のお知らせが出る", false);
                yield return Frames(tier == 10 ? 330 : 150);
                foreach (SweetController sweet in SweetController.All.Where(x => x.Launched).ToArray()) Destroy(sweet.gameObject);
                yield return Frames(4);
            }
            Must($"いちばん大きなお菓子でパーティー（{MergeSystem.Instance.Parties} 回）", MergeSystem.Instance.Parties == 1);
            for (int t = 1; t <= 4; t++) Zukan.OnMet(tiers[t - 1], false); // はじめから出てくる小さいもの
            Must("11 種類そろうと、おまけに会える", Progress.Load($"zukan_{set.id}_0") == 1);
            yield return Click("PauseButton");
            yield return Click("PauseZukanButton");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot(Path.Combine(dir, "sets_zukan.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "sets_zukan_iphone.png"), 1179, 2556);
            Must($"図鑑は遊んでいるセットのページから（{zukan.count.text}）", zukan.cells[0].label.text == set.sweets[1] && zukan.cells[^1].label.text == set.sweets[0] && zukan.count.text == Zukan.Complete);
            yield return Click("ZukanTab0");
            yield return new WaitForSecondsRealtime(0.4f);
            Must("見出しで基本のページへ", zukan.cells[^1].label.text != set.sweets[0] && zukan.tabs[0].art.sprite == zukan.tabOn);
            yield return Shot(Path.Combine(dir, "sets_zukan_basic.png"), 1080, 1920);
            yield return Click("ZukanClose");
            yield return Click("ResumeButton");
            GameManager.Instance.End(false, Words.Overflow);
            yield return Frames(200);
            yield return Shot(Path.Combine(dir, "sets_result.png"), 1080, 1920);

            StageFlow.Instance.Play(StageFlow.Timed);
            yield return Frames(40);
            Must("タイムアタックも和菓子になる", MergeSystem.Instance.tiers.All(t => t.set == wagashi));
            foreach (int mode in new[] { StageFlow.Partner, StageFlow.Daily, 1 }) // 日替わりからはタイトルへ戻るので、ステージを最後に
            {
                StageFlow.Instance.Play(mode);
                yield return Frames(40);
                Must($"ほかの遊び（{mode}）は基本セットのまま", MergeSystem.Instance.tiers.All(t => t.set == 0) && FindFirstObjectByType<SweetSpawner>().tiers.All(t => t.set == 0));
            }
            StageFlow.Instance.ToSelect();
            yield return Frames(30);
            yield return Click("FreePlay");
            yield return Frames(20);
            Must("選んだセットを覚えている", StageFlow.Instance.modes.sets[1].check.activeSelf);
            yield return Click("Set0");
            yield return Frames(20);
            yield return Click("Endless");
            yield return Frames(40);
            Must("基本セットに戻せる", MergeSystem.Instance.tiers.All(t => t.set == 0));
        }

        private static IEnumerator CheckPages(string dir)
        {
            static string Seen() => string.Join(" ", StageFlow.Instance.tiles.Select(t => t.label.text));
            Progress.Save("star_total", Progress.Load("gifts") * Items.StarsPerGift); // ここで増やす星では、プレゼントを開けない
            for (int p = 1; p < Stages.PageStars.Length; p++)
            {
                StageFlow.Instance.ToSelect();
                yield return Frames(30);
                if (!Stages.IsOpen(p))
                {
                    string before = Seen();
                    yield return Click($"Tab{p}");
                    yield return Frames(30);
                    yield return Shot(Path.Combine(dir, $"page_locked{p}.png"), 1080, 1920);
                    Debug.Log($"[Playtest] 星{Progress.TotalStars}: ページ{p + 1} は開かない={before == Seen()} 表示={StageFlow.Instance.tabs[p].need.text}");
                }
                for (int i = 1; !Stages.IsOpen(p); i++) Progress.SaveStars(i, 3);
                StageFlow.Instance.ToSelect();
                yield return Frames(26);
                yield return Shot(Path.Combine(dir, $"page_open{p}.png"), 1080, 1920);
                yield return Frames(40);
                Debug.Log($"[Playtest] 星{Progress.TotalStars}: ページ{p + 1} が開いた={Seen()}");
                yield return Shot(Path.Combine(dir, $"page{p + 1}.png"), 1080, 1920);
                yield return Shot(Path.Combine(dir, $"page{p + 1}_iphone.png"), 1179, 2556);
            }
            yield return Click("Tab0");
            yield return Frames(30);
            Debug.Log($"[Playtest] ページ1 へ戻る={Seen()}");
        }

        // プリンは 3 回で消える。ねずみは走りまわり、お菓子に重ならず、ぶつかると止まる
        private static IEnumerator CheckToys(string dir)
        {
            yield return Enter(11, null, dir);
            var pudding = FindFirstObjectByType<Pudding>();
            var log = new System.Collections.Generic.List<string>();
            for (int n = 0; n < 3; n++)
            {
                var input = FindFirstObjectByType<InputHandler>();
                while (input.spawner.Current == null) yield return null;
                input.SetAim(0f, 0f);
                yield return null;
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject); // 前に投げたものに当たらないように
                yield return null;
                int jelly = SoundPlayer.JellyCount, bump = SoundPlayer.BumpCount;
                input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
                for (int f = 0; f < 120 && SoundPlayer.JellyCount == jelly; f++) yield return null;
                for (int k = 0; k < 3; k++)
                {
                    yield return Frames(4);
                    yield return Shot(Path.Combine(dir, $"pudding{n}{k}.png"), 1080, 1920);
                }
                yield return Frames(40);
                log.Add($"{(pudding == null ? "消えた" : $"あと{pudding.Left}（半径{pudding.transform.localScale.x * 0.5f:0.00}）")} 音={SoundPlayer.JellyCount - jelly} ぽんっ={SoundPlayer.BumpCount - bump}");
            }
            Debug.Log($"[Playtest] プリン: {string.Join(" → ", log)} 仕掛けの残り={Obstacle.All.Count}");

            yield return Enter(21, "PauseButton", dir);
            var mouse = FindFirstObjectByType<ToyMouse>();
            float min = 9f, max = -9f, gap = 9f;
            void Watch()
            {
                Vector3 p = mouse.transform.position;
                min = Mathf.Min(min, p.x);
                max = Mathf.Max(max, p.x);
                foreach (var s in SweetController.All.Where(s => s.Launched)) gap = Mathf.Min(gap, (s.transform.position - p).magnitude - s.data.radius - mouse.Radius);
            }
            for (int f = 0; f < 500; f++) { Watch(); yield return null; }
            Debug.Log($"[Playtest] ねずみの動く範囲={min:0.00}〜{max:0.00}");
            min = 9f; max = -9f;
            SweetData three = MergeSystem.Instance.tiers[2];
            for (int f = 0; f < 900 && mouse.transform.position.x > -1f; f++) yield return null; // 左側にいる間に、右側をふさぐ
            var block = Instantiate(three.prefab, new Vector3(1.0f, InputHandler.SurfaceY(4.4f) + three.radius, 4.4f), Quaternion.identity);
            block.GetComponent<Rigidbody>().isKinematic = true;
            block.GetComponent<SweetController>().OnLaunched();
            for (int f = 0; f < 400; f++) { Watch(); yield return null; }
            Debug.Log($"[Playtest] お菓子の手前で折り返す={min:0.00}〜{max:0.00} いちばん近いすきま={gap:0.000}（0 以上なら重なっていない）");
            Destroy(block);
            yield return null;
            // まん中を通る瞬間に当てる
            var hand = FindFirstObjectByType<InputHandler>();
            while (hand.spawner.Current == null) yield return null;
            hand.SetAim(0f, 0f);
            for (int f = 0; f < 900 && !(Mathf.Abs(mouse.At(0.72f).x) < 0.05f); f++) yield return null;
            int squeak = SoundPlayer.SqueakCount;
            hand.spawner.Throw(hand.ThrowVelocity(hand.spawner.Current.data.radius));
            for (int f = 0; f < 90 && SoundPlayer.SqueakCount == squeak; f++) yield return null;
            float at = mouse.transform.position.x;
            for (int k = 0; k < 4; k++)
            {
                yield return Frames(6);
                yield return Shot(Path.Combine(dir, $"mouse_hit{k}.png"), 1080, 1920);
            }
            Debug.Log($"[Playtest] ねずみに当たった音={SoundPlayer.SqueakCount - squeak} 止まった={Mathf.Abs(mouse.transform.position.x - at) < 0.05f}");
            yield return Frames(60);
            Debug.Log($"[Playtest] また走り出した={Mathf.Abs(mouse.transform.position.x - at) > 0.1f}");
            // 大きなケーキがそばに来ると、逃げていく。ひとつ小さいケーキでは逃げない
            foreach (int tier in new[] { ToyMouse.ScaryTier - 1, ToyMouse.ScaryTier })
            {
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject);
                yield return null;
                SweetData big = MergeSystem.Instance.tiers[tier - 1];
                for (int f = 0; f < 900 && mouse.transform.position.x > -1.2f; f++) yield return null;
                squeak = SoundPlayer.SqueakCount;
                MergeSystem.Instance.Appear(big, new Vector3(1.1f, InputHandler.SurfaceY(3.2f) + big.radius, 3.2f), Vector3.zero, 0.5f);
                for (int f = 0; f < 400 && Obstacle.All.Contains(mouse); f++) yield return null;
                bool ran = !Obstacle.All.Contains(mouse);
                if (ran)
                    for (int k = 0; k < 4; k++)
                    {
                        yield return Shot(Path.Combine(dir, $"mouse_flee{k}.png"), 1080, 1920);
                        yield return Frames(12);
                    }
                yield return Frames(40);
                Debug.Log($"[Playtest] {big.name} が来た: 逃げた={ran} いなくなった={mouse == null} 鳴き声={SoundPlayer.SqueakCount - squeak}");
            }

            for (int stage = 12; stage <= Stages.All.Length; stage++)
                if (stage != 21 && stage != 31) yield return Enter(stage, "PauseButton", dir);
        }

        // はちみつ: すべって来たお菓子が 1 こだけ止まり、同じものを当てるとその場で合わさる。大きなケーキは止まらない
        private static IEnumerator CheckHoney(string dir)
        {
            yield return Enter(31, null, dir);
            var honey = FindFirstObjectByType<Honey>();
            Vector3 center = honey.transform.position;
            float Away(SweetController s) => new Vector2(s.transform.position.x - center.x, s.transform.position.z - center.z).magnitude;
            SweetController Thrown(int tier)
            {
                SweetData d = MergeSystem.Instance.tiers[tier - 1];
                var s = Instantiate(d.prefab, new Vector3(0f, InputHandler.SurfaceY(0.5f) + d.radius, 0.5f), Quaternion.identity).GetComponent<SweetController>();
                s.GetComponent<Rigidbody>().linearVelocity = FindFirstObjectByType<InputHandler>().ThrowVelocity(d.radius);
                s.OnLaunched(true);
                return s;
            }
            FindFirstObjectByType<InputHandler>().SetAim(0f, 0f);
            yield return null;
            yield return Shot(Path.Combine(dir, "honey_guide.png"), 1080, 1920);
            var ring = FindFirstObjectByType<InputHandler>().landingRing;
            Vector3 mark = Enumerable.Range(0, ring.positionCount).Aggregate(Vector3.zero, (sum, i) => sum + ring.GetPosition(i)) / ring.positionCount;
            Debug.Log($"[Playtest] 点線の丸が はちみつの上に出る={new Vector2(mark.x - center.x, mark.z - center.z).magnitude < 0.1f}");

            int caught = Honey.CatchCount, merged = StageFlow.Instance.Merges;
            var first = Thrown(2);
            for (int f = 0; f < 120 && honey.Held == null; f++) yield return null;
            for (int k = 0; k < 3; k++)
            {
                yield return Shot(Path.Combine(dir, $"honey_catch{k}.png"), 1080, 1920);
                yield return Frames(5);
            }
            yield return Frames(60);
            Debug.Log($"[Playtest] はちみつに止まった={honey.Held == first && Away(first) < 0.2f}（まん中から {Away(first):0.00}） 音={Honey.CatchCount - caught}");

            // ちがうお菓子を当てても、先のお菓子が残る
            var held = honey.Held;
            var other = Thrown(1);
            yield return Frames(120);
            yield return Shot(Path.Combine(dir, "honey_other.png"), 1080, 1920);
            Debug.Log($"[Playtest] ちがうお菓子を当てても、先のお菓子が残る={honey.Held == held && Away(held) < Honey.Radius}（まん中から {Away(held):0.00}） 当てたほう=({other.transform.position.x:0.0}, {other.transform.position.z:0.0})");
            Destroy(other.gameObject);
            yield return null;

            // 同じものを当てると 2 だんアップ。はちみつは また空いて、できたものは奥へすべる
            int boosts = Honey.BoostCount;
            Thrown(2);
            for (int f = 0; f < 90 && Honey.BoostCount == boosts; f++) yield return null;
            for (int k = 0; k < 4; k++)
            {
                yield return Frames(7);
                yield return Shot(Path.Combine(dir, $"honey_boost{k}.png"), 1080, 1920);
            }
            yield return Frames(120);
            var made = SweetController.All.Where(s => s.Launched).ToArray();
            Debug.Log($"[Playtest] 2だんアップ={StageFlow.Instance.Merges - merged == 1 && made.Length == 1 && made[0].data.tier == 4} はちみつが空いた={honey.Held == null} 奥へすべった={made[0].transform.position.z > center.z + 1f}");
            foreach (var s in made) Destroy(s.gameObject);
            yield return null;

            // 注文（ティア 5）を飛びこさない: 4 + 4 は 6 でなく、注文の 5 になって届く
            boosts = Honey.BoostCount;
            Thrown(4);
            yield return Frames(60);
            Thrown(4);
            yield return Frames(90);
            Debug.Log($"[Playtest] 注文の品は飛びこさない={Honey.BoostCount == boosts && !StageFlow.Instance.Missing().Any()}");
            StageFlow.Instance.Play(31);
            yield return Frames(40);
            yield return Click("StartButton");
            yield return Frames(20);
            honey = FindFirstObjectByType<Honey>();
            FindFirstObjectByType<InputHandler>().SetAim(0f, 0f);

            foreach (int tier in new[] { Honey.MaxTier, Honey.MaxTier + 1 })
            {
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject);
                yield return Frames(2);
                var big = Thrown(tier);
                yield return Frames(150);
                Debug.Log($"[Playtest] {big.data.name} は止まる={honey.Held == big} z={big.transform.position.z:0.0}");
            }
            foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject);
            yield return Frames(2);

            // 高く投げて飛びこえる間は、止まらない
            var hand = FindFirstObjectByType<InputHandler>();
            while (hand.spawner.Current == null) yield return null;
            hand.SetAim(0f, 0.75f);
            yield return Frames(2);
            caught = Honey.CatchCount;
            hand.spawner.Throw(hand.ThrowVelocity(hand.spawner.Current.data.radius));
            yield return Frames(120);
            Debug.Log($"[Playtest] 高く投げて飛びこえると止まらない={Honey.CatchCount == caught} 止まったところ z={SweetController.All.Where(s => s.Launched).Select(s => s.transform.position.z).DefaultIfEmpty(-9f).Max():0.0}");

            // 最初の高さのまま投げると、はちみつに落ちる
            StageFlow.Instance.Play(31);
            yield return Frames(40);
            yield return Click("StartButton");
            hand = FindFirstObjectByType<InputHandler>();
            while (hand.spawner.Current == null) yield return null;
            yield return Frames(4);
            yield return Shot(Path.Combine(dir, "honey_first.png"), 1080, 1920);
            hand.spawner.Throw(hand.ThrowVelocity(hand.spawner.Current.data.radius));
            yield return Frames(120);
            Debug.Log($"[Playtest] そのまま投げても はちみつに止まる={FindFirstObjectByType<Honey>().Held != null}");

            // ハチは 1 ぴきだけ。お菓子が止まったはちみつへ飛んでいく
            StageFlow.Instance.Play(34);
            yield return Frames(40);
            yield return Click("StartButton");
            yield return Frames(20);
            int bees = Honey.All.Count(h => h.bee.gameObject.activeSelf);
            var target = Honey.All.OrderByDescending(h => h.transform.position.x).First();
            Vector3 home = Honey.All.First(h => h.bee.gameObject.activeSelf).bee.position;
            SweetData small = MergeSystem.Instance.tiers[2];
            Instantiate(small.prefab, target.transform.position + new Vector3(0f, small.radius, -0.3f), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
            for (int k = 0; k < 3; k++)
            {
                yield return Frames(14);
                yield return Shot(Path.Combine(dir, $"honey_bee{k}.png"), 1080, 1920);
            }
            yield return Frames(80);
            Vector3 now = Honey.All.First(h => h.bee.gameObject.activeSelf).bee.position;
            Debug.Log($"[Playtest] ハチの数={bees} 止まったはちみつへ移った={target.Held != null && Mathf.Abs(now.z - target.transform.position.z) < 0.9f && Mathf.Abs(home.z - target.transform.position.z) > 1.2f} (奥行き {home.z:0.0} → {now.z:0.0})");
        }

        // くるくるお皿: 乗る → 回る → 同じものが近づいて合わさる → のこり +1 → 育つとおりる
        private static IEnumerator CheckPlate(string dir)
        {
            yield return Enter(41, null, dir);
            var hand = FindFirstObjectByType<InputHandler>();
            var flow = StageFlow.Instance;
            var plate = SpinPlate.All[0];
            Vector3 center = plate.transform.position;
            float Away(SweetController s) => new Vector2(s.transform.position.x - center.x, s.transform.position.z - center.z).magnitude;
            SweetController Put(int tier, float x, float z)
            {
                SweetData d = MergeSystem.Instance.tiers[tier - 1];
                var s = Instantiate(d.prefab, new Vector3(center.x + x, InputHandler.SurfaceY(center.z + z) + d.radius, center.z + z), Quaternion.identity).GetComponent<SweetController>();
                s.OnLaunched();
                return s;
            }
            SweetController Thrown(int tier, float lift = 0.5f)
            {
                hand.SetAim(0f, lift);
                SweetData d = MergeSystem.Instance.tiers[tier - 1];
                var s = Instantiate(d.prefab, hand.transform.position + Vector3.up * d.radius, Quaternion.identity).GetComponent<SweetController>();
                s.GetComponent<Rigidbody>().linearVelocity = hand.ThrowVelocity(d.radius);
                s.OnLaunched(true);
                return s;
            }
            IEnumerator Clear()
            {
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject);
                yield return Frames(3);
            }

            hand.SetAim(0f, 0f);
            yield return Frames(2);
            yield return Shot(Path.Combine(dir, "plate_guide.png"), 1080, 1920);
            var one = Thrown(2);
            for (int f = 0; f < 120 && plate.Riders.Count == 0; f++) yield return null;
            yield return Frames(50);
            float turned = 0f, far = 0f, near = 9f;
            Vector3 last = one.transform.position - center;
            for (int f = 0; f < 300; f++)
            {
                yield return null;
                Vector3 now = one.transform.position - center;
                turned += Vector3.SignedAngle(last, now, Vector3.down);
                last = now;
                far = Mathf.Max(far, Away(one));
                near = Mathf.Min(near, Away(one));
                if (f is 0 or 70 or 140 or 210) yield return Shot(Path.Combine(dir, $"plate_turn{f / 70}.png"), 1080, 1920);
            }
            Debug.Log($"[Playtest] お皿に乗った={plate.Riders.Contains(one)} 5 秒で回った角度={turned:0} まん中から {near:0.00}〜{far:0.00}");

            // ちがうお菓子は、いっしょに回る。3 こまで
            Put(1, 0.6f, 0.4f);
            Put(3, -0.6f, 0.5f);
            yield return Frames(100);
            int full = plate.Riders.Count;
            yield return Shot(Path.Combine(dir, "plate_three.png"), 1080, 1920);
            var fourth = Thrown(4);
            yield return Frames(200);
            yield return Shot(Path.Combine(dir, "plate_full.png"), 1080, 1920);
            Debug.Log($"[Playtest] 3 こ乗った={full == 3} 4 こめは乗らない={!plate.Riders.Contains(fourth) && plate.Riders.Count == 3} 4 こめの場所=({fourth.transform.position.x:0.0}, {fourth.transform.position.z:0.0})");
            yield return Clear();

            // 反対がわの同じお菓子と、近づいて合わさる。のこりが 1 つ増える
            int left = flow.ThrowsLeft, used = flow.Used, bonus = SpinPlate.BonusCount;
            Put(3, 0f, 0.75f);
            Put(3, 0f, -0.75f);
            int took = 0;
            for (; took < 240 && SpinPlate.BonusCount == bonus; took++) yield return null;
            for (int k = 0; k < 4; k++)
            {
                yield return Frames(7);
                yield return Shot(Path.Combine(dir, $"plate_bonus{k}.png"), 1080, 1920);
            }
            yield return Frames(60);
            Debug.Log($"[Playtest] 同じものが近づいて合わさった={SpinPlate.BonusCount == bonus + 1}（{took / 60f:0.0} 秒） のこり {left} → {flow.ThrowsLeft} できたものも回っている={plate.Riders.Count == 1 && plate.Riders[0].data.tier == 4}");
            yield return Clear();

            // 育つと、おりて奥へすべる
            Put(SpinPlate.MaxTier, 0.7f, 0f);
            Put(SpinPlate.MaxTier, -0.7f, 0f);
            yield return Frames(200);
            var big = SweetController.All.Where(s => s.Launched).ToArray();
            yield return Shot(Path.Combine(dir, "plate_off.png"), 1080, 1920);
            Debug.Log($"[Playtest] 大きくなると、おりて奥へすべる={big.Length == 1 && big[0].data.tier == SpinPlate.MaxTier + 1 && plate.Riders.Count == 0 && big[0].transform.position.z > center.z + 0.8f} z={big[0].transform.position.z:0.0}");
            yield return Clear();

            // 最後の 1 投で合わさると、続けられる
            while (hand.spawner.Current == null) yield return null;
            while (flow.ThrowsLeft > 1) flow.OnThrown();
            Put(hand.spawner.Current.data.tier, 0f, 0.3f);
            yield return Frames(30);
            hand.SetAim(0f, 0.5f);
            yield return Frames(2);
            hand.spawner.Throw(hand.ThrowVelocity(hand.spawner.Current.data.radius));
            int none = flow.ThrowsLeft;
            for (int f = 0; f < 300 && flow.ThrowsLeft == 0; f++) yield return null;
            yield return Frames(90);
            Debug.Log($"[Playtest] 最後の 1 投で合わさった: のこり {none} → {flow.ThrowsLeft} 手元に次が出た={hand.spawner.Current != null} 終わっていない={!GameManager.Instance.IsGameOver}");
            yield return Shot(Path.Combine(dir, "plate_last.png"), 1080, 1920);
            foreach (var (tier, count) in StageFlow.Stage.orders)
                for (int i = 0; i < count; i++) flow.TryDeliver(MergeSystem.Instance.tiers[tier - 1], new Vector3(0f, 1f, 3f));
            yield return Frames(420);
            Debug.Log($"[Playtest] お皿で投数がもどったときの結果: {flow.resultInfo.text.Replace("\n", " / ")}");
            yield return Shot(Path.Combine(dir, "plate_result.png"), 1080, 1920);
        }

        // タイトル → あそびかた → （はじめての人は）ステージ 1 のお手本 → 投げる → 合わせる
        // どのパネルも × で閉じて、1 つ前へ戻れること
        private static IEnumerator CheckClose(string dir)
        {
            StageFlow.Instance.ToTitle();
            yield return Frames(40);
            yield return Click("TitleHowToButton");
            yield return Frames(30);
            yield return Click("HowToClose");
            Closed("あそびかた → タイトル", !FindFirstObjectByType<TitleView>().howToPanel.activeSelf && StageFlow.Current == StageFlow.Title);
            StageFlow.Instance.ToSelect();
            yield return Frames(20);
            yield return Shot(Path.Combine(dir, "close_select.png"), 1179, 2556);
            yield return Click("SelectClose");
            yield return Frames(2);
            Debug.Log($"[Playtest] シーンを読み直しても、ボタンの音が途切れない={UiSound.Sounding}");
            yield return Frames(20);
            Closed("選択 → タイトル", StageFlow.Current == StageFlow.Title);
            StageFlow.Instance.Play(10);
            yield return Frames(40);
            yield return Shot(Path.Combine(dir, "close_intro.png"), 1179, 2556);
            yield return Click("IntroClose");
            yield return Frames(20);
            Closed("説明 → 選択", StageFlow.Current == StageFlow.Select);
            StageFlow.Instance.Play(4);
            yield return Frames(40);
            yield return Click("StartButton");
            yield return Frames(20);
            yield return Click("PauseButton");
            yield return Shot(Path.Combine(dir, "close_pause.png"), 1179, 2556);
            yield return Click("PauseHowToButton");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Click("HowToClose");
            Closed("あそびかた → ポーズ", PauseMenu.IsPaused && !FindFirstObjectByType<TitleView>().howToPanel.activeSelf);
            yield return Click("PauseClose");
            yield return Frames(3);
            Closed("ポーズ → 再開（投げていない）", !PauseMenu.IsPaused && StageFlow.Instance.Used == 0 && StageFlow.Current == 4);
            yield return CheckMusic();
            foreach (bool cleared in new[] { false, true })
            {
                StageFlow.Instance.Play(cleared ? 10 : 4); // 10 は猫が 3 びき座る
                yield return Frames(40);
                yield return Click("StartButton");
                GameManager.Instance.End(cleared, cleared ? Words.Clear : Words.OutOfThrows);
                for (int f = 0; f < 900 && !StageFlow.Instance.resultPanel.activeSelf; f++) yield return null;
                yield return Frames(40);
                yield return Shot(Path.Combine(dir, $"close_{(cleared ? "clear" : "fail")}.png"), 1179, 2556);
                yield return Click("ResultClose");
                yield return Frames(20);
                Closed(cleared ? "クリア → 選択" : "失敗 → 選択", StageFlow.Current == StageFlow.Select);
            }
        }

        // 遊んでいる間と、選択・タイトルとで曲が替わること。次のステージややり直しでは、続きから鳴り続けること
        private static IEnumerator CheckMusic()
        {
            int stage = StageFlow.Current;
            yield return new WaitForSecondsRealtime(2.5f);
            string play = Music.Playing;
            StageFlow.Instance.Retry();
            yield return new WaitForSecondsRealtime(0.5f);
            string retry = Music.State;
            StageFlow.Instance.ToSelect();
            yield return new WaitForSecondsRealtime(2.5f);
            string select = Music.Playing, state = Music.State;
            StageFlow.Instance.ToTitle();
            yield return new WaitForSecondsRealtime(0.5f);
            string title = Music.Playing;
            StageFlow.Instance.Play(stage);
            yield return new WaitForSecondsRealtime(0.4f);
            string change = Music.State;
            yield return new WaitForSecondsRealtime(2f);
            string again = Music.Playing;
            string all = $"遊び={play} 選択={select} タイトル={title} ステージ={again}";
            if (all == "遊び=Bgm_Play 選択=Bgm タイトル=Bgm ステージ=Bgm_Play") Debug.Log($"[Playtest] 曲の切り替え=True {all}");
            else Debug.LogError($"[Playtest] 曲の切り替えがおかしい {all}");
            Debug.Log($"[Playtest] やり直した直後: {retry} / 選択: {state} / 切り替え中: {change}");
        }

        private static void Closed(string what, bool ok)
        {
            if (ok) Debug.Log($"[Playtest] × {what}=True");
            else Debug.LogError($"[Playtest] × {what}: 戻れていない（いま {StageFlow.Current}）");
        }

        private static IEnumerator Frames(int count)
        {
            for (int f = 0; f < count; f++) yield return null;
        }

        private static IEnumerator CheckTitle(string dir)
        {
            StageFlow.Instance.ToTitle();
            for (int f = 0; f < 3; f++) yield return null;
            var title = FindFirstObjectByType<TitleView>();
            for (int n = 0; n < 6; n++) // 起動画面からのつなぎ
            {
                yield return Shot(Path.Combine(dir, $"title_open{n}.png"), 1179, 2556);
                for (int f = 0; f < 7; f++) yield return null;
            }
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] タイトル={title.panel.gameObject.activeSelf} お菓子なし={SweetController.All.Count == 0} おおいが消えた={!title.cover.gameObject.activeSelf}");
            int eaten = SoundPlayer.EatCount;
            for (int n = 0; n < 9; n++)
            {
                yield return Shot(Path.Combine(dir, $"title{n}.png"), 1179, 2556);
                for (int f = 0; f < 14; f++) yield return null;
            }
            yield return Shot(Path.Combine(dir, "title_169.png"), 1080, 1920);
            for (int n = 0; n < 2; n++) // 横広の画面は HUD の倍率が変わるので、落ち着いてからもう一度撮る
                yield return Shot(Path.Combine(dir, "title_tablet.png"), 1536, 2048);
            yield return Shot(Path.Combine(dir, "title_iphone.png"), 1179, 2556);
            yield return Click("TitleHowToButton");
            for (int f = 0; f < 40; f++) yield return null;
            Debug.Log($"[Playtest] あそびかた={title.howToPanel.activeSelf} やってみる={title.tryButton.activeSelf}");
            yield return Shot(Path.Combine(dir, "howto.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "howto_iphone.png"), 1179, 2556);
            yield return Click("HowToOkButton");
            yield return null;
            bool closed = !title.howToPanel.activeSelf, first = Tutorial.FirstTime;
            yield return Click("TitleStartButton");
            for (int f = 0; f < 40; f++) yield return null;
            Debug.Log($"[Playtest] あそびかたが閉じた={closed} はじめて={first} START の行き先={StageFlow.Current}（はじめてなら 1、そうでなければ -1）");
            if (!first) yield break;

            var tutorial = FindFirstObjectByType<Tutorial>();
            bool quiet = !tutorial.bubble.gameObject.activeSelf;
            yield return Click("StartButton");
            float low = 1f, high = 0f, left = 0f, right = 0f;
            for (int f = 0; f < 400; f++)
            {
                yield return null;
                (low, high) = (Mathf.Min(low, tutorial.input.Lift), Mathf.Max(high, tutorial.input.Lift));
                (left, right) = (Mathf.Min(left, tutorial.input.Aim), Mathf.Max(right, tutorial.input.Aim));
                if (f % 45 == 40) yield return Shot(Path.Combine(dir, $"tutorial{f / 45}.png"), 1179, 2556);
            }
            Debug.Log($"[Playtest] お手本: 説明の間は出ない={quiet} 出ている={tutorial.Running} 左右={left:0.00}〜{right:0.00} 上下={low:0.00}〜{high:0.00} 投げた数={StageFlow.Instance.Used}（0 のまま）");
            yield return Shot(Path.Combine(dir, "tutorial_169.png"), 1080, 1920);

            tutorial.input.spawner.Throw(tutorial.input.ThrowVelocity(0.4f));
            for (int f = 0; f < 30; f++) yield return null;
            yield return Shot(Path.Combine(dir, "tutorial_good.png"), 1179, 2556);
            bool palmGone = !tutorial.palm.gameObject.activeSelf;
            for (int f = 0; f < 110; f++) yield return null;
            yield return Shot(Path.Combine(dir, "tutorial_same.png"), 1179, 2556);
            string said = tutorial.text.text;
            yield return Pair(1, 0f, 4f);
            for (int f = 0; f < 40; f++) yield return null;
            yield return Shot(Path.Combine(dir, "tutorial_grown.png"), 1179, 2556);
            string then = tutorial.text.text;
            for (int f = 0; f < 150; f++) yield return null;
            Debug.Log($"[Playtest] 投げたあと: 肉球が消えた={palmGone} ことば={said.Replace("\n", "")} → {then} 終わった={!tutorial.Running && !tutorial.bubble.gameObject.activeSelf} もう出さない={!Tutorial.FirstTime}");
            yield return Click("PauseButton");
            yield return null;
            yield return Shot(Path.Combine(dir, "pause_iphone.png"), 1179, 2556);
            yield return Click("PauseHowToButton");
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log($"[Playtest] ポーズからのあそびかた={FindFirstObjectByType<TitleView>().howToPanel.activeSelf} やってみるは出ない={!FindFirstObjectByType<TitleView>().tryButton.activeSelf}");
            yield return Shot(Path.Combine(dir, "howto_pause.png"), 1179, 2556);
            FindFirstObjectByType<PauseMenu>().Back();
            bool paused = PauseMenu.IsPaused;
            yield return Click("StagesButton");
            for (int f = 0; f < 10; f++) yield return null;
            FindFirstObjectByType<PauseMenu>().Back();
            for (int f = 0; f < 10; f++) yield return null;
            Debug.Log($"[Playtest] 戻る: あそびかた → ポーズ={paused} 選択 → タイトル={StageFlow.Current == StageFlow.Title}");
        }

        // 選択 → 注文を届ける → クリア → 次のステージ → 投げる数切れ
        private static IEnumerator CheckStages(string dir)
        {
            yield return Click("ResultStagesButton");
            for (int i = 0; i < 20; i++) yield return null;
            Debug.Log($"[Playtest] 選択画面={StageFlow.Instance.selectPanel.activeSelf} お菓子なし={SweetController.All.Count == 0}");
            yield return Shot(Path.Combine(dir, "stage_select.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "stage_select_iphone.png"), 1179, 2556);

            yield return Click("Stage4");
            for (int i = 0; i < 40; i++) yield return null;
            Debug.Log($"[Playtest] 説明画面={StageFlow.Instance.introPanel.activeSelf} 説明中はお菓子なし={SweetController.All.Count == 0}");
            yield return Shot(Path.Combine(dir, "stage_intro.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "stage_intro_iphone.png"), 1179, 2556);
            yield return Click("StartButton");
            for (int i = 0; i < 20; i++) yield return null;
            var flow = StageFlow.Instance;
            var spawner = FindFirstObjectByType<SweetSpawner>();
            Debug.Log($"[Playtest] ステージ={StageFlow.Current} 残り={flow.ThrowsLeft} 手持ち={spawner.Current?.data.tier}");
            yield return Shot(Path.Combine(dir, "stage_play.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "stage_play_iphone.png"), 1179, 2556);
            for (int n = 0; n < 4; n++) // 3 回まで入れ替わり、4 回目は何も起きない
            {
                int held = spawner.Current.data.tier, next = spawner.NextData.tier, left = flow.ThrowsLeft;
                yield return Click(n == 1 ? "SwapBadge" : "NextCard"); // はみ出した印の部分でも効くこと
                if (n == 0)
                {
                    for (int f = 0; f < 8; f++) yield return null;
                    yield return Shot(Path.Combine(dir, "swap.png"), 1080, 1920);
                }
                for (int f = 0; f < 5; f++) yield return null;
                Debug.Log($"[Playtest] 入れ替え{n + 1}回目: 手元 {held}→{spawner.Current.data.tier} NEXT {next}→{spawner.NextData.tier} 残り{spawner.swaps}回 投げる数は変わらない={left == flow.ThrowsLeft} 手元は1つ={SweetController.All.Count == 1}");
            }
            yield return Shot(Path.Combine(dir, "swap_empty.png"), 1080, 1920);
            yield return Pair(4);
            for (int n = 0; n < 9; n++)
            {
                for (int f = 0; f < 10; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"stage_fly{n}.png"), 1080, 1920);
            }
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] 1 品目: 届いた音={SoundPlayer.DeliverCount} カウンターに残っていない={SweetController.All.All(s => !s.Launched)} まだ続く={!GameManager.Instance.IsGameOver}");
            yield return Shot(Path.Combine(dir, "stage_half.png"), 1080, 1920);
            yield return Pair(5);
            for (int f = 0; f < 130; f++) yield return null;
            for (int n = 0; n < 4; n++)
            {
                yield return Shot(Path.Combine(dir, $"stage_clear{n}.png"), 1080, 1920);
                for (int f = 0; f < 25; f++) yield return null;
            }
            Debug.Log($"[Playtest] クリア={GameManager.Instance.Cleared} 結果={flow.resultPanel.activeSelf} 音={SoundPlayer.ClearCount}");
            yield return Shot(Path.Combine(dir, "stage_clear.png"), 1080, 1920);

            Stages.All[4].throws = 2;
            yield return Click("NextStageButton");
            for (int i = 0; i < 40; i++) yield return null;
            yield return Click("StartButton");
            for (int i = 0; i < 20; i++) yield return null;
            flow = StageFlow.Instance;
            var input = FindFirstObjectByType<InputHandler>();
            for (int n = 0; n < 2; n++)
            {
                while (input.spawner.Current == null) yield return null;
                input.SetAim(n - 0.5f, 0.5f);
                yield return null;
                if (n == 1) yield return Shot(Path.Combine(dir, "stage_last.png"), 1080, 1920);
                input.spawner.Throw(input.ThrowVelocity(input.spawner.Current.data.radius));
            }
            for (int f = 0; f < 340; f++) yield return null;
            Debug.Log($"[Playtest] 次のステージ={StageFlow.Current} 投げる数切れ={GameManager.Instance.IsGameOver && !GameManager.Instance.Cleared} 題={flow.resultTitle.text}");
            yield return Shot(Path.Combine(dir, "stage_fail.png"), 1080, 1920);
            yield return CheckBoxes(dir);
        }

        // 箱: となりの合成で開く / 遠い合成では開かない / リボンは 2 回 / 最後のステージのお祝い
        private static IEnumerator CheckBoxes(string dir)
        {
            yield return Enter(6, "ResultStagesButton", dir);
            Debug.Log($"[Playtest] 箱の数={GiftBox.Boxes.Count} 中身={GiftBox.Boxes[0].Content.tier}");
            yield return Pair(1, 0f, 1.5f);
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] 遠くの合成では開かない={GiftBox.Boxes.Count == 1}");
            yield return Pair(2, 1.3f, 5.4f);
            for (int n = 0; n < 4; n++)
            {
                for (int f = 0; f < 12; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"box_open{n}.png"), 1080, 1920);
            }
            Debug.Log($"[Playtest] となりの合成で開いた={GiftBox.Boxes.Count == 0} 中身が出た={SweetController.All.Any(s => s.Launched && s.data.tier == 6)} 音={SoundPlayer.OpenBoxCount}");

            yield return Enter(8, "PauseButton", dir);
            yield return Pair(2, 1.3f, 5.0f);
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] リボン 1 回目: まだ箱がある={GiftBox.Boxes.Count == 1} 残り={GiftBox.Boxes.Select(b => b.Locks).DefaultIfEmpty(-1).First()}");
            yield return Shot(Path.Combine(dir, "box_ribbon.png"), 1080, 1920);
            yield return Pair(2, -1.3f, 5.0f);
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] リボン 2 回目で開いた={GiftBox.Boxes.Count == 0}");

            foreach (int stage in new[] { 7, 9, 10 }) yield return Enter(stage, "PauseButton", dir);
            yield return Pair(10, 0f, 2.2f);
            for (int n = 0; n < 8; n++)
            {
                for (int f = 0; f < 45; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"party{n}.png"), 1080, 1920);
            }
            Debug.Log($"[Playtest] 最後のステージ クリア={GameManager.Instance.Cleared} 題={StageFlow.Instance.resultTitle.text} 猫={StageFlow.Instance.resultCats.Count(c => c.gameObject.activeSelf)} 次へボタン={StageFlow.Instance.nextButton.activeSelf}（次のページが開いていれば True: {Stages.IsOpen(1)}）");
            yield return CheckItems(dir);
        }

        // 星を 5 つ集めるとプレゼント → 虹色マカロン / 猫パンチ / いれかえ
        private static IEnumerator CheckItems(string dir)
        {
            static int N(Items.Kind k) => Items.Count(k);
            var bar = FindFirstObjectByType<ItemBar>();
            for (int f = 0; f < 600 && !bar.giftOk.activeInHierarchy; f++)
            {
                if (f % 20 == 0 && bar.giftPanel.activeSelf) yield return Shot(Path.Combine(dir, "gift_box.png"), 1080, 1920);
                yield return null;
            }
            for (int f = 0; f < 30; f++) yield return null;
            Debug.Log($"[Playtest] プレゼント={bar.giftPanel.activeSelf} 中身={bar.giftName.text} 数=({N(Items.Kind.Rainbow)}, {N(Items.Kind.Paw)}, {N(Items.Kind.Swap)}) メーターの残り={Items.Gauge}");
            yield return Shot(Path.Combine(dir, "gift.png"), 1080, 1920);
            yield return Click("GiftOkButton");
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] プレゼントが閉じた={!bar.giftPanel.activeSelf}");
            yield return Shot(Path.Combine(dir, "gift_after.png"), 1080, 1920);

            // 残り 2 種類は、選択画面で続けて開く（たまっていた星の分）
            Items.AddStars(10);
            yield return Click("ResultStagesButton");
            for (int f = 0; f < 10; f++) yield return null; // シーンの読み直しを待つ
            for (int n = 0; n < 2; n++)
            {
                bar = FindFirstObjectByType<ItemBar>();
                for (int f = 0; f < 200 && !bar.giftOk.activeInHierarchy; f++) yield return null;
                for (int f = 0; f < 30; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"gift_{n + 2}.png"), 1080, 1920);
                yield return Click(n == 0 ? "GiftOkButton" : "GiftClose");
                for (int f = 0; f < 10; f++) yield return null;
            }
            for (int f = 0; f < 60; f++) yield return null;
            Debug.Log($"[Playtest] 3 種類そろった=({N(Items.Kind.Rainbow)}, {N(Items.Kind.Paw)}, {N(Items.Kind.Swap)}) 閉じた={!bar.giftPanel.activeSelf}");
            yield return Shot(Path.Combine(dir, "select_items.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "select_items_iphone.png"), 1179, 2556);

            yield return Click("Stage7");
            for (int i = 0; i < 40; i++) yield return null;
            yield return Click("StartButton");
            for (int i = 0; i < 20; i++) yield return null;
            yield return Shot(Path.Combine(dir, "item_hud.png"), 1080, 1920);
            yield return Shot(Path.Combine(dir, "item_hud_iphone.png"), 1179, 2556);
            var input = FindFirstObjectByType<InputHandler>();
            var spawner = input.spawner;
            int throws = StageFlow.Instance.ThrowsLeft, delivered = SoundPlayer.DeliverCount;
            SweetData five = MergeSystem.Instance.tiers[4];
            Instantiate(five.prefab, new Vector3(0f, InputHandler.SurfaceY(1.5f) + five.radius, 1.5f), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
            input.SetAim(0f, 0f);
            yield return Click("RainbowButton");
            for (int f = 0; f < 6; f++) yield return null;
            Debug.Log($"[Playtest] にじいろを持った={spawner.Current.Wild} 残り={N(Items.Kind.Rainbow)} 投げる数は変わらない={throws == StageFlow.Instance.ThrowsLeft} 手元は1つ={SweetController.All.Count(s => !s.Launched) == 1}");
            yield return Shot(Path.Combine(dir, "item_rainbow.png"), 1080, 1920);
            spawner.Throw(input.ThrowVelocity(spawner.Current.data.radius));
            for (int f = 0; f < 200; f++) yield return null;
            Debug.Log($"[Playtest] にじいろ + ティア5 → ティア6 が届いた={SoundPlayer.DeliverCount == delivered + 1}");

            foreach (var (tier, x, z) in new[] { (1, -0.8f, 0.2f), (3, 0.7f, 0.6f), (4, -0.6f, 1.6f), (7, 0.4f, 3.2f) })
            {
                SweetData d = MergeSystem.Instance.tiers[tier - 1];
                var body = Instantiate(d.prefab, new Vector3(x, InputHandler.SurfaceY(z) + d.radius, z), Quaternion.identity);
                body.GetComponent<Rigidbody>().isKinematic = true; // 順番を確かめるため、動かさない
                body.GetComponent<SweetController>().OnLaunched();
            }
            for (int f = 0; f < 60; f++) yield return null;
            yield return Click("PawButton");
            for (int n = 0; n < 8; n++)
            {
                for (int f = 0; f < 4; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"paw{n}.png"), 1080, 1920);
            }
            for (int f = 0; f < 80; f++) yield return null;
            Debug.Log($"[Playtest] 猫パンチ: のこったのは={string.Join(",", SweetController.All.Where(s => s.Launched).Select(s => s.data.tier))}（7 だけなら正しい） 回数={SoundPlayer.PunchCount} 残り={N(Items.Kind.Paw)} ボタンが消えた={GameObject.Find("PawButton") == null}");

            spawner.swaps = 0;
            yield return Click("NextCard");
            for (int f = 0; f < 5; f++) yield return null;
            Debug.Log($"[Playtest] 無料の回数を使い切ったあとの入れ替え: アイテムの残り={N(Items.Kind.Swap)}（2 → 1）");
        }

        // 選択画面からステージに入る。from = いまの画面から選択へ戻るためのボタン
        private static IEnumerator Enter(int stage, string from, string dir)
        {
            if (from == null) StageFlow.Instance.ToSelect();
            else yield return Click(from);
            if (from == "PauseButton") yield return Click("StagesButton");
            for (int i = 0; i < 20; i++) yield return null;
            if (GameObject.Find($"Stage{stage}") == null) yield return Click($"Tab{Stages.Page(stage)}");
            for (int i = 0; i < 24; i++) yield return null;
            yield return Click($"Stage{stage}");
            for (int i = 0; i < 40; i++) yield return null;
            yield return Shot(Path.Combine(dir, $"intro_{stage}.png"), 1080, 1920);
            yield return Click("StartButton");
            for (int i = 0; i < 20; i++) yield return null;
            yield return Shot(Path.Combine(dir, $"begin_{stage}.png"), 1080, 1920);
        }

        private static IEnumerator Pair(int tier, float x = 0f, float z = 4f)
        {
            SweetData d = MergeSystem.Instance.tiers[tier - 1];
            for (int s = -1; s <= 1; s += 2)
                Instantiate(d.prefab, new Vector3(x + s * d.radius * 0.8f, InputHandler.SurfaceY(z) + d.radius, z), Quaternion.identity).GetComponent<SweetController>().OnLaunched();
            yield return null;
        }

        // ポーズ中は時間が止まり、再開で戻ること。ボタンは本物のクリックと同じ経路で押す
        private static IEnumerator CheckPause(string dir)
        {
            yield return Shot(Path.Combine(dir, "start.png"), 1080, 1920);
            yield return Click("PauseButton");
            yield return null;
            float t0 = Time.time;
            yield return Shot(Path.Combine(dir, "pause.png"), 1080, 1920);
            for (int i = 0; i < 10; i++) yield return null;
            if (!PauseMenu.IsPaused) yield break;
            bool stopped = PauseMenu.IsPaused && Mathf.Approximately(Time.time, t0);
            // 音楽と効果音の入り切り
            float before = Music.Volume;
            yield return Click("PauseMusic");
            yield return Click("PauseSound");
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot(Path.Combine(dir, "pause_mute.png"), 1080, 1920);
            float muted = Music.Volume;
            bool effects = SoundSettings.EffectsOn;
            yield return Click("PauseMusic");
            yield return Click("PauseSound");
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log($"[Playtest] BGM ポーズ中={before:0.00} 切る={muted:0.00} 入れ直す={Music.Volume:0.00} 効果音 切る={!effects} 入れ直す={SoundSettings.EffectsOn} / {Music.State}");
            yield return Click("ResumeButton");
            yield return null;
            yield return null;
            Debug.Log($"[Playtest] ポーズで停止={stopped} 再開={!PauseMenu.IsPaused && Time.time > t0}");
        }

        // 画面を出さない実行では Overlay の Canvas が描かれず当たり判定も作られないので、カメラ描画に切り替えて押す
        // 代わりの広告は実時間で 0.5 秒かかる。コマ数で待つと、Mac が速いときに終わる前に進んでしまう
        private static IEnumerator AdOver()
        {
            for (float until = Time.realtimeSinceStartup + 5f; Ads.Showing && Time.realtimeSinceStartup < until;) yield return null;
        }

        private static IEnumerator Click(string name)
        {
            Camera cam = Camera.main;
            var canvas = GameObject.Find("HUD").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            yield return null;
            cam.Render();
            yield return null;
            var events = UnityEngine.EventSystems.EventSystem.current;
            var rt = (RectTransform)GameObject.Find(name).transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var data = new UnityEngine.EventSystems.PointerEventData(events) { position = at };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().Raycast(data, hits);
            string top = hits.Count > 0 ? hits[0].gameObject.name : "なし";
            // 手元にお菓子があるときのボタンは、触っても投げる操作にならないこと（押すと消えるものがあるので、押す前に調べる）
            bool canThrow = UnityEngine.Object.FindFirstObjectByType<SweetSpawner>().Current != null && !GameManager.Instance.IsGameOver && !PauseMenu.IsPaused && !StageFlow.Instance.encore.Busy;
            if (canThrow && !PauseMenu.IsOverButton(at)) Debug.LogError($"[Playtest] {name} に触ると投げてしまう");
            if (top != name)
            {
                Debug.LogError($"[Playtest] {name} を押せない（一番手前: {top}）");
                yield break;
            }
            int sounds = UiSound.Count + SoundPlayer.SwapCount;
            UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            int played = UiSound.Count + SoundPlayer.SwapCount - sounds;
            if (played != (SoundSettings.EffectsOn ? 1 : 0)) Debug.LogError($"[Playtest] {name} を押した音が {played} 回鳴った");
        }

        // 何も無いカウンターに投げ、最高点と、落ちた場所・止まった場所を測る
        private static IEnumerator CheckThrows(string dir, InputHandler input, SweetSpawner spawner)
        {
            // 画面の端から触っても、限界まで動かせるか（右端 85% から右へ、下端 20% から下へ）
            float a = 0f, l = 0.5f;
            for (int px = 918; px < 1010; px++) a = InputHandler.Drag(a, -1f, 1f, px, px + 1, 1080, input.moveGain);
            for (int px = 384; px > 120; px--) l = InputHandler.Drag(l, 0f, 1f, px, px - 1, 1920, input.liftGain);
            Debug.Log($"[Playtest] 端からのドラッグ: 右={a:0.00}（1 で右端） 下={l:0.00}（0 ですべる）");

            foreach (var (aim, lift, name) in new[] { (0f, 0f, "slide"), (0f, 0.3f, "low"), (0f, 0.6f, "mid"), (0f, 1f, "lob"), (1f, 0f, "right_slide"), (-1f, 0.6f, "left_mid"), (1f, 1f, "right_lob") })
            {
                while (spawner.Current == null) yield return null;
                input.SetAim(aim, lift);
                yield return null;
                yield return null;
                yield return Shot(Path.Combine(dir, $"aim_{name}.png"), 1080, 1920);
                var s = spawner.Current;
                float r = s.data.radius, top = 0f, landZ = -9f;
                spawner.Throw(input.ThrowVelocity(r));
                for (int f = 0; f < 260; f++)
                {
                    yield return null;
                    float height = s.transform.position.y - r - InputHandler.SurfaceY(s.transform.position.z);
                    top = Mathf.Max(top, height);
                    if (f > 10 && landZ < -8f && height < 0.05f) landZ = s.transform.position.z;
                }
                Vector3 e = s.transform.position;
                Debug.Log($"[Playtest] 投げ方 {name}: 最高点={top:0.00} 着地z={landZ:0.00} 停止=({e.x:0.00}, {e.z:0.00}) 半径={r}");
                foreach (var x in SweetController.All.Where(x => x.Launched).ToArray()) Destroy(x.gameObject);
                yield return null;
            }
        }

        // 同じお菓子を 2 つ重ねて合成させ、キラキラを写す
        private static IEnumerator CheckEffect(string dir)
        {
            var tiers = MergeSystem.Instance.tiers;
            foreach (int tier in new[] { 1, 2, 4, 6, 10 })
            {
                SweetData d = tiers[tier - 1];
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = new Vector3(s * d.radius * 0.8f, InputHandler.SurfaceY(4f) + d.radius, 4f);
                    Instantiate(d.prefab, p, Quaternion.identity).GetComponent<SweetController>().OnLaunched();
                }
                for (int f = 0; f < 12; f++) yield return null;
                yield return Shot(Path.Combine(dir, $"merge_{tier + 1}.png"), 1080, 1920);
                for (int f = 0; f < 80; f++) yield return null;
                Debug.Log($"[Playtest] 合成 {tier}→{tier + 1}: {SweetController.All.Any(s => s.Launched && s.data.tier == tier + 1)}");
                while (MergeSystem.Instance.Leaving) yield return null; // 奥のケーキへ飛んでいくのを待つ
                foreach (var s in SweetController.All.Where(s => s.Launched).ToArray()) Destroy(s.gameObject);
                yield return null;
            }
        }

        private static IEnumerator Shot(string path, int w, int h)
        {
            Camera cam = Camera.main;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var canvas = GameObject.Find("HUD").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            cam.targetTexture = rt;
            yield return null; // 画角・HUD の再計算を待つ
            yield return null;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            // 画角と HUD の大きさを撮影の前後で変えないため、描画先とカメラ描画の設定は残したまま次の Shot で差し替える
            Destroy(tex);
        }
    }
}
