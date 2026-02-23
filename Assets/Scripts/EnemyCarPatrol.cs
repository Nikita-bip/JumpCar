using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyCarPatrol : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5.5f;

    [Header("Bounds")]
    [SerializeField] private bool useCameraBounds = true;
    [SerializeField] private Camera cam;
    [SerializeField] private float screenPadding = 0.1f;

    [Header("Flip")]
    [SerializeField] private SpriteRenderer sprite;

    private Rigidbody2D rb;
    private Collider2D col;

    private int dir = 1;
    private float halfWidth = 0.25f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>(true);
        if (!cam) cam = Camera.main;

        CacheHalfWidth();
        ApplyFlip();
    }

    public void Configure(float speed, int startDir, bool useCamBounds, Camera camera, float padding)
    {
        moveSpeed = speed;
        dir = startDir == 0 ? 1 : (startDir > 0 ? 1 : -1);

        useCameraBounds = useCamBounds;
        cam = camera ? camera : Camera.main;
        screenPadding = padding;

        CacheHalfWidth();
        ApplyFlip();
    }

    private void CacheHalfWidth()
    {
        if (col != null) halfWidth = col.bounds.extents.x;
        else if (sprite != null) halfWidth = sprite.bounds.extents.x;
    }

    private void FixedUpdate()
    {
        Patrol();
    }

    private void Patrol()
    {
        float leftX, rightX;

        if (useCameraBounds && cam != null && cam.orthographic)
        {
            leftX = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x + halfWidth + screenPadding;
            rightX = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x - halfWidth - screenPadding;
        }
        else
        {
            leftX = -10f;
            rightX = 10f;
        }

        int newDir = dir;
        if (transform.position.x <= leftX) newDir = 1;
        if (transform.position.x >= rightX) newDir = -1;

        if (newDir != dir)
        {
            dir = newDir;
            ApplyFlip();
        }

        rb.linearVelocity = new Vector2(dir * moveSpeed, 0f);
    }

    private void ApplyFlip()
    {
        if (!sprite) return;
        sprite.flipX = (dir < 0);
    }
}