using System.Collections.Generic;
using UnityEngine;

public class LaneSpawner : MonoBehaviour
{
    private const string PREF_BEST_LANE = "BEST_LANE";

    [Header("References")]
    [SerializeField] private Transform lanesRoot;
    [SerializeField] private Lane lanePrefab;
    [SerializeField] private JumpCarController player;

    [Header("Spacing")]
    [SerializeField] private bool autoSpacingFromFirstTwo = true;
    [SerializeField] private float verticalSpacing = 4.0f;

    [Header("Buffer ahead")]
    [SerializeField] private int keepAheadCount = 12;

    [Header("Indexing")]
    [SerializeField] private bool autoReindexExistingByY = true;

    private readonly List<Lane> lanes = new();
    private int topIndex = -1;
    private float topY = 0f;

    private int bestLaneIndex;

    private void Awake()
    {
        if (!lanesRoot) lanesRoot = GameObject.Find("Lanes")?.transform;
        if (!player) player = FindFirstObjectByType<JumpCarController>();

        bestLaneIndex = PlayerPrefs.GetInt(PREF_BEST_LANE, -1);

        CollectExisting();
        DetectSpacing();
        InitTop();

        ApplyBestToExisting();

        EnsureAhead();
    }

    private void Update()
    {
        if (!player || !lanePrefab || !lanesRoot) return;
        EnsureAhead();
    }

    private void CollectExisting()
    {
        lanes.Clear();
        if (!lanesRoot) return;

        lanesRoot.GetComponentsInChildren(true, lanes);
        if (lanes.Count == 0) return;

        if (autoReindexExistingByY)
        {
            lanes.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
            for (int i = 0; i < lanes.Count; i++)
                lanes[i].index = i;
        }
        else
        {
            lanes.Sort((a, b) => a.index.CompareTo(b.index));
        }
    }

    private void ApplyBestToExisting()
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            var lane = lanes[i];
            if (!lane) continue;

            lane.ResetVisual();

            if (bestLaneIndex > 0 && lane.index == bestLaneIndex)
                lane.MarkBest();
        }
    }

    private void DetectSpacing()
    {
        if (!autoSpacingFromFirstTwo) return;
        if (lanes.Count < 2) return;

        lanes.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
        float y0 = lanes[0].transform.position.y;
        float y1 = lanes[1].transform.position.y;

        float d = Mathf.Abs(y1 - y0);
        if (d > 0.01f) verticalSpacing = d;
    }

    private void InitTop()
    {
        if (lanes.Count == 0)
        {
            topIndex = -1;
            topY = lanesRoot.position.y;
            return;
        }

        Lane top = lanes[0];
        for (int i = 1; i < lanes.Count; i++)
            if (lanes[i].index > top.index) top = lanes[i];

        topIndex = top.index;
        topY = top.transform.position.y;
    }

    private void EnsureAhead()
    {
        int playerLane = player ? player.CurrentLaneIndex : 0;
        int needTop = playerLane + keepAheadCount;

        while (topIndex < needTop)
            SpawnNext();
    }

    private void SpawnNext()
    {
        topIndex++;
        topY += verticalSpacing;

        Lane lane = Instantiate(lanePrefab, lanesRoot);
        lane.index = topIndex;

        Vector3 p = lane.transform.position;
        lane.transform.position = new Vector3(p.x, topY, p.z);

        lane.ResetVisual();

        if (bestLaneIndex > 0 && lane.index == bestLaneIndex)
            lane.MarkBest();

        lanes.Add(lane);
    }
}