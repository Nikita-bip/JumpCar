using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform lanesRoot;
    [SerializeField] private EnemyCarPatrol enemyPrefab;
    [SerializeField] private JumpCarController player;
    [SerializeField] private Camera cam;

    [Header("Lane detection")]
    [SerializeField] private LayerMask laneMask;
    [SerializeField] private float groundRayDistance = 5f;

    [Header("Spawn window (buffer ahead)")]
    [SerializeField] private int spawnAheadCount = 10;
    [Range(0f, 1f)]
    [SerializeField] private float spawnChance = 0.75f;
    [SerializeField] private bool avoidPlayerLane = true;

    [Header("Never spawn on these lanes")]
    [SerializeField] private int neverSpawnUpToIndexInclusive = 0;

    [Header("Spawn placement")]
    [SerializeField] private float screenPadding = 0.2f;
    [SerializeField] private float yOffsetAboveLane = 0.25f;
    [SerializeField] private float avoidPlayerXRadius = 1.5f;

    [Header("Enemy speed")]
    [SerializeField] private float minSpeed = 4.0f;
    [SerializeField] private float maxSpeed = 8.0f;
    [SerializeField] private float speedAddPerScore = 0.08f;
    [SerializeField] private float randomSpeedJitter = 0.6f;

    private readonly List<Lane> lanes = new();
    private readonly Dictionary<int, EnemyCarPatrol> enemyByLaneIndex = new();

    private int lastPlayerLane = int.MinValue;

    private void Awake()
    {
        if (!cam) cam = Camera.main;
        if (!player) player = FindFirstObjectByType<JumpCarController>();
    }

    private IEnumerator Start()
    {
        yield return new WaitForFixedUpdate();

        CacheLanes();

        int detected = DetectPlayerLaneIndex();
        if (player != null)
        {
            lastPlayerLane = detected;
        }
        else
        {
            lastPlayerLane = 0;
        }

        EnsureSpawnWindow(lastPlayerLane);
    }

    private void Update()
    {
        if (!player || enemyPrefab == null) return;

        int curLane = player.CurrentLaneIndex;

        if (curLane == 0)
            curLane = Mathf.Max(curLane, DetectPlayerLaneIndex());

        if (curLane != lastPlayerLane)
        {
            lastPlayerLane = curLane;
            CacheLanes();
            EnsureSpawnWindow(curLane);
        }
    }

    private int DetectPlayerLaneIndex()
    {
        if (!player) return 0;

        var col = player.GetComponent<Collider2D>();
        Vector2 origin = col ? (Vector2)col.bounds.center : (Vector2)player.transform.position;

        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundRayDistance, laneMask);
        if (hit.collider != null)
        {
            var lane = hit.collider.GetComponent<Lane>();
            if (lane != null) return lane.index;
        }

        return player.CurrentLaneIndex;
    }

    private void CacheLanes()
    {
        lanes.Clear();

        if (!lanesRoot) lanesRoot = GameObject.Find("Lanes")?.transform;
        if (!lanesRoot)
        {
            Debug.LogError("EnemySpawner: lanesRoot не назначен (объект Lanes).");
            return;
        }

        lanesRoot.GetComponentsInChildren(true, lanes);
        lanes.Sort((a, b) => a.index.CompareTo(b.index));
    }

    private void EnsureSpawnWindow(int playerLaneIndex)
    {
        if (lanes.Count == 0) return;

        int from = playerLaneIndex + 1;
        int to = playerLaneIndex + spawnAheadCount;

        for (int i = 0; i < lanes.Count; i++)
        {
            Lane lane = lanes[i];
            if (!lane) continue;

            int idx = lane.index;

            if (idx <= neverSpawnUpToIndexInclusive) continue;

            if (idx < from || idx > to) continue;

            if (avoidPlayerLane && idx == playerLaneIndex) continue;

            if (enemyByLaneIndex.ContainsKey(idx)) continue;

            if (Random.value > spawnChance) continue;

            SpawnEnemyOnLane(lane);
        }
    }

    private void SpawnEnemyOnLane(Lane lane)
    {
        if (!lane) return;

        if (enemyByLaneIndex.ContainsKey(lane.index)) return;

        float leftX = -10f, rightX = 10f;
        if (cam != null && cam.orthographic)
        {
            leftX = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x + screenPadding;
            rightX = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x - screenPadding;
        }

        float spawnX = Random.Range(leftX, rightX);
        if (player != null)
        {
            float px = player.transform.position.x;
            if (Mathf.Abs(spawnX - px) < avoidPlayerXRadius)
            {
                spawnX = (spawnX < px) ? px - avoidPlayerXRadius : px + avoidPlayerXRadius;
                spawnX = Mathf.Clamp(spawnX, leftX, rightX);
            }
        }

        var laneCol = lane.GetComponent<Collider2D>();
        float laneTopY = laneCol ? laneCol.bounds.max.y : lane.transform.position.y;

        var enemy = Instantiate(enemyPrefab, new Vector3(spawnX, 0f, 0f), Quaternion.identity);

        var enemyCol = enemy.GetComponent<Collider2D>();
        float enemyHalfH = enemyCol ? enemyCol.bounds.extents.y : 0.25f;

        const float skin = 0.01f;
        float spawnY = laneTopY + enemyHalfH + skin;

        enemy.transform.position = new Vector3(spawnX, spawnY, 0f);

        float baseSpeed = Random.Range(minSpeed, maxSpeed);
        float jitter = Random.Range(-randomSpeedJitter, randomSpeedJitter);
        float speed = Mathf.Max(0.5f, baseSpeed + jitter + (player ? player.Score * speedAddPerScore : 0f));

        int startDir = Random.value < 0.5f ? -1 : 1;

        enemy.Configure(speed, startDir, true, cam, screenPadding);

        enemyByLaneIndex[lane.index] = enemy;

        var token = enemy.gameObject.AddComponent<EnemyLaneToken>();
        token.Init(this, lane.index);
    }

    private void Unregister(int laneIndex)
    {
        enemyByLaneIndex.Remove(laneIndex);
    }

    private class EnemyLaneToken : MonoBehaviour
    {
        private EnemySpawner spawner;
        private int laneIndex;

        public void Init(EnemySpawner s, int idx)
        {
            spawner = s;
            laneIndex = idx;
        }

        private void OnDestroy()
        {
            if (spawner) spawner.Unregister(laneIndex);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!player) return;
        var col = player.GetComponent<Collider2D>();
        Vector2 origin = col ? (Vector2)col.bounds.center : (Vector2)player.transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + Vector2.down * groundRayDistance);
    }
#endif
}