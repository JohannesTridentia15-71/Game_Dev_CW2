using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class NPCWander : MonoBehaviour
{
    public Collider2D wanderArea;

    [Header("Behaviour")]
    public float speed = 1.5f;
    public float minIdleTime = 1f;
    public float maxIdleTime = 4f;
    public bool spriteFacesLeft = false;

    [Header("Obstacle avoidance")]
    public LayerMask obstacleLayers = ~0;
    public int maxPickAttempts = 30;
    [Tooltip("Extra clearance added to the path check")]
    public float pathMargin = 0.05f;

    [Header("Stuck detection")]
    public float stuckCheckInterval = 0.3f;
    [Range(0.1f, 0.9f)] public float minProgressRatio = 0.4f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator animator;
    private SpriteRenderer sr;
    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    private Vector2 target;
    private float idleTimer;
    private float bodyRadius;
    private bool isWalking;

    private float stuckTimer;
    private Vector2 lastCheckPos;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        Vector3 ext = col.bounds.extents;
        bodyRadius = Mathf.Min(ext.x, ext.y) + pathMargin;

        filter = new ContactFilter2D();
        filter.useTriggers = false;
        filter.SetLayerMask(obstacleLayers);

        StartIdle();
    }

    void FixedUpdate()
    {
        if (!isWalking)
        {
            idleTimer -= Time.fixedDeltaTime;
            if (idleTimer <= 0f) StartWalking();
            return;
        }

        Vector2 current = rb.position;

        // Arrived? (uses the real position, not the intended one)
        if (Vector2.Distance(current, target) < 0.05f)
        {
            StartIdle();
            return;
        }

        Vector2 next = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);
        Face(target.x - current.x);
        rb.MovePosition(next);

        // Stuck check: are we actually getting anywhere?
        stuckTimer += Time.fixedDeltaTime;
        if (stuckTimer >= stuckCheckInterval)
        {
            float moved = Vector2.Distance(current, lastCheckPos);
            float expected = speed * stuckTimer;

            if (moved < expected * minProgressRatio)
            {
                StartIdle();   // give up on this point, pick a new one after a pause
                return;
            }

            lastCheckPos = current;
            stuckTimer = 0f;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isWalking) return;
        if (((1 << collision.gameObject.layer) & obstacleLayers) == 0) return;

        if (PickTarget())
            ResetStuckCheck();
        else
            StartIdle();
    }

    void StartIdle()
    {
        isWalking = false;
        idleTimer = Random.Range(minIdleTime, maxIdleTime);
        animator.SetBool("isWalking", false);
    }

    void StartWalking()
    {
        if (PickTarget())
        {
            isWalking = true;
            ResetStuckCheck();
            animator.SetBool("isWalking", true);
        }
        else
        {
            idleTimer = 1f;
        }
    }

    void ResetStuckCheck()
    {
        stuckTimer = 0f;
        lastCheckPos = rb.position;
    }

    bool PickTarget()
    {
        Bounds b = wanderArea.bounds;

        for (int i = 0; i < maxPickAttempts; i++)
        {
            Vector2 p = new Vector2(
                Random.Range(b.min.x, b.max.x),
                Random.Range(b.min.y, b.max.y));

            if (!wanderArea.OverlapPoint(p)) continue;
            if (PathBlocked(p)) continue;

            target = p;
            return true;
        }
        return false;
    }

    bool PathBlocked(Vector2 to)
    {
        Vector2 from = rb.position;
        Vector2 dir = to - from;
        float dist = dir.magnitude;
        if (dist < 0.01f) return false;
        dir /= dist;

        Vector2 castOrigin = (Vector2)col.bounds.center;
        int count = Physics2D.CircleCast(castOrigin, bodyRadius, dir, filter, hits, dist);

        for (int i = 0; i < count; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == col || c == wanderArea) continue;

            // Already touching this surface but heading away from it: not a blocker
            if (hits[i].fraction == 0f && Vector2.Dot(hits[i].normal, dir) > 0.01f) continue;

            return true;
        }
        return false;
    }

    void Face(float dx)
    {
        if (Mathf.Abs(dx) > 0.001f)
            sr.flipX = spriteFacesLeft ? dx > 0 : dx < 0;
    }
}