using System.Collections;
using UnityEngine;

public class Lane : MonoBehaviour
{
    [Min(0)] public int index = 0;

    [Header("Lane renderer")]
    [SerializeField] private SpriteRenderer laneRenderer;

    [Header("Colors")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color scoredColor = Color.green;
    [SerializeField] private Color bestColor = Color.yellow;

    [Header("Bounce")]
    [SerializeField] private float bounceDown = 0.12f;
    [SerializeField] private float downTime = 0.06f;
    [SerializeField] private float upTime = 0.10f;

    private bool scored;
    private bool isBest;

    private Vector3 initialLocalPos;
    private Coroutine bounceRoutine;

    private void Awake()
    {
        if (!laneRenderer)
            laneRenderer = GetComponentInChildren<SpriteRenderer>(true);

        initialLocalPos = transform.localPosition;
    }

    public void ResetVisual()
    {
        scored = false;
        isBest = false;

        if (!laneRenderer)
            laneRenderer = GetComponentInChildren<SpriteRenderer>(true);

        if (laneRenderer)
            laneRenderer.color = defaultColor;
    }

    public void MarkScored()
    {
        if (scored) return;
        if (isBest) return;

        scored = true;

        if (!laneRenderer)
            laneRenderer = GetComponentInChildren<SpriteRenderer>(true);

        if (laneRenderer)
            laneRenderer.color = scoredColor;
    }

    public void MarkBest()
    {
        isBest = true;

        if (!laneRenderer)
            laneRenderer = GetComponentInChildren<SpriteRenderer>(true);

        if (laneRenderer)
            laneRenderer.color = bestColor;
    }

    public void Bounce()
    {
        if (bounceRoutine != null) StopCoroutine(bounceRoutine);
        bounceRoutine = StartCoroutine(BounceCo());
    }

    private IEnumerator BounceCo()
    {
        initialLocalPos = transform.localPosition;
        Vector3 downPos = initialLocalPos + Vector3.down * bounceDown;

        float t = 0f;
        while (t < downTime)
        {
            float k = downTime <= 0f ? 1f : t / downTime;
            transform.localPosition = Vector3.Lerp(initialLocalPos, downPos, k);
            t += Time.deltaTime;
            yield return null;
        }
        transform.localPosition = downPos;

        t = 0f;
        while (t < upTime)
        {
            float k = upTime <= 0f ? 1f : t / upTime;
            transform.localPosition = Vector3.Lerp(downPos, initialLocalPos, k);
            t += Time.deltaTime;
            yield return null;
        }
        transform.localPosition = initialLocalPos;

        bounceRoutine = null;
    }
}