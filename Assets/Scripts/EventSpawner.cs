using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ゲーム開始時に、事象データからランダムに選んで、配置場所にランダムに置く。
/// 空のゲームオブジェクト（例：EventSpawner）に付け、子に SpawnPoint を並べる。
/// </summary>
public class EventSpawner : MonoBehaviour
{
    [Header("事象")]
    [Tooltip("出てくる可能性のある事象データをすべて入れる")]
    [SerializeField] List<EventData> eventPool = new List<EventData>();

    [Tooltip("1回のプレイで置く人数")]
    [SerializeField, Min(1)] int spawnCount = 5;

    [Tooltip("違反ではない人を最低何人置くか")]
    [SerializeField, Min(0)] int minNonViolation = 1;

    [Header("配置")]
    [Tooltip("事象データにモデルがないときに使うPrefab（Interactable付きのカプセルなど）")]
    [SerializeField] GameObject defaultNpcPrefab;

    [Tooltip("配置場所。空なら、この下にある SpawnPoint を自動で使う")]
    [SerializeField] List<SpawnPoint> spawnPoints = new List<SpawnPoint>();

    [Tooltip("ゲーム開始時に自動で配置する")]
    [SerializeField] bool spawnOnStart = true;

    [Tooltip("乱数の種。-1なら毎回ちがう配置。数字を入れると毎回同じ配置になる（テスト用）")]
    [SerializeField] int seed = -1;

    /// <summary>今回置いた人たち。ゴール判定やリザルト集計で使う。</summary>
    public IReadOnlyList<Interactable> Spawned => spawned;
    readonly List<Interactable> spawned = new List<Interactable>();

    /// <summary>配置が終わったときに呼ばれる。</summary>
    public static event Action<EventSpawner> SpawnCompleted;

    void Start()
    {
        if (spawnOnStart) Spawn();
    }

    /// <summary>今の配置を消して、新しくランダムに置き直す（リトライでも使う）。</summary>
    [ContextMenu("置き直す")]
    public void Spawn()
    {
        Clear();

        var rng = seed >= 0 ? new System.Random(seed) : new System.Random();

        // 配置場所を集めて混ぜる
        var points = new List<SpawnPoint>(spawnPoints);
        points.RemoveAll(p => p == null);
        if (points.Count == 0) points.AddRange(GetComponentsInChildren<SpawnPoint>());
        if (points.Count == 0)
        {
            Debug.LogWarning("EventSpawner：配置場所（SpawnPoint）がありません");
            return;
        }
        Shuffle(points, rng);

        // 人数が足りなくなる原因をコンソールに出す
        int validEvents = eventPool.FindAll(e => e != null).Count;
        if (points.Count < spawnCount)
            Debug.LogWarning($"EventSpawner：配置場所が{points.Count}か所しかないので、{spawnCount}人ではなく{points.Count}人までしか置けません");
        if (validEvents < spawnCount)
            Debug.LogWarning($"EventSpawner：事象データが{validEvents}個しかないので、{spawnCount}人ではなく{validEvents}人までしか置けません");

        // 置く事象を選ぶ
        var chosen = ChooseEvents(rng, Mathf.Min(spawnCount, points.Count));
        if (chosen.Count == 0)
        {
            Debug.LogWarning("EventSpawner：事象データ（Event Pool）が入っていません");
            return;
        }

        for (int i = 0; i < chosen.Count; i++)
        {
            var data = chosen[i];
            var point = points[i];
            var prefab = data.npcPrefab != null ? data.npcPrefab : defaultNpcPrefab;
            if (prefab == null)
            {
                Debug.LogWarning($"EventSpawner：{data.title} のPrefabがなく、デフォルトのPrefabも空です");
                continue;
            }

            var go = Instantiate(prefab, point.transform.position, point.transform.rotation, transform);
            go.name = $"NPC_{data.eventId}_{data.title}";
            PlaceOnGround(go, point.transform.position.y);

            // 話しかけられるようにする（Prefabに付いていなければ追加する）
            var interactable = go.GetComponent<Interactable>();
            if (interactable == null) interactable = go.AddComponent<Interactable>();
            if (go.GetComponentInChildren<Collider>() == null) go.AddComponent<CapsuleCollider>();

            interactable.eventData = data;
            interactable.eventId = data.eventId;
            interactable.canInteract = true;
            spawned.Add(interactable);
        }

        Debug.Log($"EventSpawner：{spawned.Count}人を配置しました");
        SpawnCompleted?.Invoke(this);
    }

    /// <summary>違反ではない人を最低 minNonViolation 人入れながら、重ならないように選ぶ。</summary>
    List<EventData> ChooseEvents(System.Random rng, int count)
    {
        var pool = new List<EventData>(eventPool);
        pool.RemoveAll(e => e == null);
        Shuffle(pool, rng);

        var result = new List<EventData>();
        var nonViolations = pool.FindAll(e => !e.isViolation);
        int needNon = Mathf.Min(minNonViolation, nonViolations.Count, count);
        for (int i = 0; i < needNon; i++)
        {
            result.Add(nonViolations[i]);
            pool.Remove(nonViolations[i]);
        }

        for (int i = 0; i < pool.Count && result.Count < count; i++) result.Add(pool[i]);

        Shuffle(result, rng); // 違反ではない人がいつも同じ場所にならないように混ぜる
        return result;
    }

    /// <summary>モデルの足元（一番下）が、配置場所の高さにくるように持ち上げる。</summary>
    static void PlaceOnGround(GameObject go, float groundY)
    {
        // 置いた直後は当たり判定の位置が古いままのことがあるので、先に更新する
        Physics.SyncTransforms();

        // 見た目（Renderer）の大きさを優先して使う。なければ当たり判定を使う
        Bounds? bounds = null;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (bounds == null) bounds = r.bounds; else { var b = bounds.Value; b.Encapsulate(r.bounds); bounds = b; }
        }
        if (bounds == null)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>())
            {
                if (bounds == null) bounds = col.bounds; else { var b = bounds.Value; b.Encapsulate(col.bounds); bounds = b; }
            }
        }
        if (bounds == null) return;
        float lift = groundY - bounds.Value.min.y;
        go.transform.position += Vector3.up * lift;
        Physics.SyncTransforms();
    }

    void Clear()
    {
        foreach (var npc in spawned)
        {
            if (npc != null) Destroy(npc.gameObject);
        }
        spawned.Clear();
    }

    static void Shuffle<T>(IList<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
