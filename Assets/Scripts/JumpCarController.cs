using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
public class JumpCarController : MonoBehaviour
{
    [Header("Auto move")]
    [SerializeField] private float moveSpeed = 6f;

    [Tooltip("Если включено — границы езды = видимые границы камеры (по X)")]
    [SerializeField] private bool useCameraBounds = true;
    [SerializeField] private Camera cam;
    [SerializeField] private float screenPadding = 0.1f;

    // запасной вариант (если useCameraBounds выключен)
    [SerializeField] private Transform leftBound;
    [SerializeField] private Transform rightBound;

    [Header("Flip")]
    [SerializeField] private SpriteRenderer sprite;

    [Header("Jump (press = jump now, hold = higher)")]
    [SerializeField] private float tapJumpVelocity = 10f;
    [SerializeField] private float holdAddVelocityPerSecond = 22f;
    [SerializeField] private float maxHoldTime = 0.28f;
    [SerializeField, Range(0.1f, 1f)] private float releaseCut = 0.5f;

    [Header("Ground")]
    [SerializeField] private LayerMask laneMask;
    [SerializeField] private float ignoreGroundAfterJump = 0.06f;

    [Header("Score UI")]
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.8f;

    [Header("VFX")]
    [SerializeField] private ParticleSystem smokePrefab;
    [SerializeField] private Transform smokeAnchor;
    [SerializeField] private Vector2 smokeOffset = new Vector2(-0.6f, -0.1f);
    [SerializeField] private bool smokeOnlyWhenGrounded = true;

    private ParticleSystem smokeInstance;

    private const string PREF_BEST_SCORE = "BEST_SCORE";
    private const string PREF_BEST_LANE = "BEST_LANE";

    [SerializeField] private TextMeshProUGUI bestText;

    private int bestScoreSaved;
    private int bestLaneSaved;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;

    private int dir = 1;
    private bool grounded;

    private bool holdInput;
    private bool boosting;
    private float boostTime;
    private float lastJumpTime;

    private float halfWidth = 0.25f;

    private int bestLaneIndex = int.MinValue;
    private int score = 0;
    public int Score => score;
    public int CurrentLaneIndex => currentLaneIndex;
    private int currentLaneIndex = 0;
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();

        if (!sprite)
            sprite = GetComponentInChildren<SpriteRenderer>(true);

        if (!cam)
            cam = Camera.main;

        CacheHalfWidth();
        ApplyFlip();
        UpdateScoreUI();

        bestScoreSaved = PlayerPrefs.GetInt(PREF_BEST_SCORE, 0);
        bestLaneSaved = PlayerPrefs.GetInt(PREF_BEST_LANE, 0);
        UpdateBestUI();

        if (!audioSource)
            audioSource = GetComponent<AudioSource>();

        if (!audioSource)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        SetupSmoke();
    }

    private void SetupSmoke()
    {
        if (smokeAnchor == null)
            smokeAnchor = transform;

        if (smokePrefab == null) return;

        smokeInstance = Instantiate(smokePrefab, smokeAnchor);
        smokeInstance.transform.localPosition = Vector3.zero;
        smokeInstance.transform.localRotation = Quaternion.identity;

        UpdateSmokeTransform();
    }

    private void CacheHalfWidth()
    {
        if (bodyCollider != null)
        {
            halfWidth = bodyCollider.bounds.extents.x;
            return;
        }
        if (sprite != null) halfWidth = sprite.bounds.extents.x;
    }

    private void Update()
    {
        UpdateGround();

        if (Input.GetMouseButtonDown(0))
        {
            holdInput = true;
            if (grounded) StartJump();
        }

        if (Input.GetMouseButtonUp(0))
        {
            holdInput = false;
            boosting = false;

            if (rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * releaseCut);
        }
    }

    private void FixedUpdate()
    {
        AutoMove();
        ApplyHoldBoost();
        UpdateSmokeEmission();
    }

    private void StartJump()
    {
        PlayJumpSound();

        lastJumpTime = Time.time;

        boosting = true;
        boostTime = 0f;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, tapJumpVelocity);
    }

    private void PlayJumpSound()
    {
        if (!audioSource || !jumpClip) return;
        audioSource.PlayOneShot(jumpClip, jumpVolume);
    }

    private void ApplyHoldBoost()
    {
        if (!boosting) return;
        if (!holdInput) { boosting = false; return; }
        if (boostTime >= maxHoldTime) { boosting = false; return; }
        if (rb.linearVelocity.y <= 0f) { boosting = false; return; }

        float add = holdAddVelocityPerSecond * Time.fixedDeltaTime;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y + add);
        boostTime += Time.fixedDeltaTime;
    }

    private void AutoMove()
    {
        float leftX, rightX;

        if (useCameraBounds && cam != null && cam.orthographic)
        {
            leftX = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, 0f)).x + halfWidth + screenPadding;
            rightX = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, 0f)).x - halfWidth - screenPadding;
        }
        else
        {
            leftX = leftBound ? leftBound.position.x : -10f;
            rightX = rightBound ? rightBound.position.x : 10f;
        }

        int newDir = dir;

        if (transform.position.x <= leftX) newDir = 1;
        if (transform.position.x >= rightX) newDir = -1;

        if (newDir != dir)
        {
            dir = newDir;
            ApplyFlip();
        }

        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
    }

    private void ApplyFlip()
    {
        if (!sprite) return;
        sprite.flipX = (dir < 0);
        UpdateSmokeTransform();
    }

    private void UpdateSmokeTransform()
    {
        if (!smokeInstance) return;

        float x = (dir > 0) ? smokeOffset.x : -smokeOffset.x;
        float y = smokeOffset.y;

        smokeInstance.transform.localPosition = new Vector3(x, y, 0f);
    }

    private void UpdateSmokeEmission()
    {
        if (!smokeInstance) return;

        if (!smokeOnlyWhenGrounded) return;

        var emission = smokeInstance.emission;

        if (grounded)
        {
            if (!smokeInstance.isPlaying) smokeInstance.Play();
            emission.enabled = true;
        }
        else
        {
            emission.enabled = false;
        }
    }

    private void UpdateGround()
    {
        grounded = false;
        if (bodyCollider == null) return;

        if (Time.time - lastJumpTime < ignoreGroundAfterJump)
            return;

        grounded = bodyCollider.IsTouchingLayers(laneMask);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if ((laneMask.value & (1 << collision.gameObject.layer)) == 0)
            return;

        bool landingFromAbove = false;
        var contacts = collision.contacts;
        for (int i = 0; i < contacts.Length; i++)
        {
            if (contacts[i].normal.y > 0.5f) { landingFromAbove = true; break; }
        }

        if (!landingFromAbove) return;

        var lane = collision.collider.GetComponent<Lane>();
        if (lane == null) return;

        currentLaneIndex = lane.index;

        if (TryRegisterLanding(lane.index))
        {
            lane.MarkScored();
            lane.Bounce();

            if (score > bestScoreSaved)
            {
                bestScoreSaved = score;
                bestLaneSaved = lane.index;

                PlayerPrefs.SetInt(PREF_BEST_SCORE, bestScoreSaved);
                PlayerPrefs.SetInt(PREF_BEST_LANE, bestLaneSaved);
                PlayerPrefs.Save();

                UpdateBestUI();
            }
        }
    }

    private void UpdateBestUI()
    {
        if (bestText)
            bestText.text = $"Best: {bestScoreSaved}";
        else if (scoreText)
            scoreText.text = $"{score}\nBest: {bestScoreSaved}";
    }

    private bool TryRegisterLanding(int laneIndex)
    {
        if (bestLaneIndex == int.MinValue)
        {
            bestLaneIndex = laneIndex;
            score = 0;
            UpdateScoreUI();
            return false;
        }

        if (laneIndex > bestLaneIndex)
        {
            score += (laneIndex - bestLaneIndex);
            bestLaneIndex = laneIndex;
            UpdateScoreUI();
            return true;
        }

        return false;
    }


    private void UpdateScoreUI()
    {
        if (scoreText)
            scoreText.text = score.ToString();
    }
}