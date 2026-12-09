using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EagleWander : MonoBehaviour
{
    public Collider2D wanderArea;

    [Header("Movement")]
    public float walkSpeed = 1f;
    public float flySpeed = 3f;
    public float minIdleTime = 1f;
    public float maxIdleTime = 4f;
    public bool spriteFacesLeft = false;

    [Header("Flying")]
    [Tooltip("Trips longer than this distance are flown instead of walked")]
    public float flyDistanceThreshold = 4f;
    [Tooltip("How far above the ground the sprite is drawn while flying")]
    public float flyHeight = 0.8f;
    public float liftSpeed = 2f;

    [Header("Obstacle avoidance (walking only)")]
    public LayerMask obstacleLayers = ~0;
    public int maxPickAttempts = 30;
    public float pathMargin = 0.05f;

    [Header("Stuck detection (walking only)")]
    public float stuckCheckInterval = 0.3f;
    [Range(0.1f, 0.9f)] public float minProgressRatio = 0.4f;

    private enum State { Idle, Walking, TakingOff, Flying, Landing }
    private State state;

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator animator;
    private SpriteRenderer sr;
    private Transform visual;
    private Vector3 visualStartLocal;

    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    private readonly Collider2D[] overlaps = new Collider2D[8];

    private Vector2 target;
    private float idleTimer;
    private float bodyRadius;
    private float height;
    private float targetHeight;
    private float stuckTimer;
    private Vector2 lastCheckPos;
    private bool isPaused;

    public void SetPaused(bool paused)
    {
        if (isPaused == paused) return;
        isPaused = paused;

        if (isPaused)
        {
            if (rb != null)
                rb.linearVelocity = Vector2.zero;

            if (animator != null)
            {
                animator.SetBool("isWalking", false);
                if (state != State.Flying && state != State.TakingOff && state != State.Landing)
                    animator.SetBool("isFlying", false);
            }
        }
        else
        {
            ResetStuckCheck();
            if (animator != null)
            {
                animator.SetBool("isWalking", state == State.Walking);
                animator.SetBool("isFlying", state == State.TakingOff || state == State.Flying || state == State.Landing);
            }
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        // The sprite and Animator live on a child so only the sprite is lifted
        animator = GetComponentInChildren<Animator>();
        if (animator == null || animator.transform == transform)
        {
            Debug.LogError("EagleWander: put the Sprite Renderer and Animator on a CHILD object of this one.", this);
            enabled = false;
            return;
        }
        visual = animator.transform;
        sr = visual.GetComponent<SpriteRenderer>();
        visualStartLocal = visual.localPosition;

        Vector3 ext = col.bounds.extents;
        bodyRadius = Mathf.Min(ext.x, ext.y) + pathMargin;

        filter = new ContactFilter2D();
        filter.useTriggers = false;
        filter.SetLayerMask(obstacleLayers);

        StartIdle();
    }

    // Smooth visual lift, every frame
    void Update()
    {
        if (isPaused) return;

        height = Mathf.MoveTowards(height, targetHeight, liftSpeed * Time.deltaTime);
        visual.localPosition = visualStartLocal + Vector3.up * height;
    }

    // Logic and movement, in physics steps
    void FixedUpdate()
    {
        if (isPaused) return;

        switch (state)
        {
            case State.Idle:
                idleTimer -= Time.fixedDeltaTime;
                if (idleTimer <= 0f) StartTrip();
                break;

            case State.Walking:
                WalkStep();
                break;

            case State.TakingOff:
                if (height >= flyHeight - 0.001f) state = State.Flying;
                break;

            case State.Flying:
                if (FlyStep())
                {
                    state = State.Landing;
                    targetHeight = 0f;
                }
                break;

            case State.Landing:
                if (height <= 0.001f)
                {
                    col.enabled = true;                    // solid again on the ground
                    animator.SetBool("isFlying", false);
                    StartIdle();
                }
                break;
        }
    }

    void WalkStep()
    {
        Vector2 current = rb.position;

        if (Vector2.Distance(current, target) < 0.05f)
        {
            StartIdle();
            return;
        }

        Vector2 next = Vector2.MoveTowards(current, target, walkSpeed * Time.fixedDeltaTime);
        Face(target.x - current.x);
        rb.MovePosition(next);

        stuckTimer += Time.fixedDeltaTime;
        if (stuckTimer >= stuckCheckInterval)
        {
            float moved = Vector2.Distance(current, lastCheckPos);
            float expected = walkSpeed * stuckTimer;

            if (moved < expected * minProgressRatio)
            {
                StartIdle();
                return;
            }

            lastCheckPos = current;
            stuckTimer = 0f;
        }
    }

    // Returns true when it has arrived
    bool FlyStep()
    {
        Vector2 current = rb.position;
        Vector2 next = Vector2.MoveTowards(current, target, flySpeed * Time.fixedDeltaTime);
        Face(target.x - current.x);
        rb.MovePosition(next);
        return Vector2.Distance(next, target) < 0.05f;
    }

    // Walking into something unexpected: choose a nearby walkable point instead
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (state != State.Walking) return;
        if (((1 << collision.gameObject.layer) & obstacleLayers) == 0) return;

        if (PickTrip(true, out _))
            ResetStuckCheck();
        else
            StartIdle();
    }

    void StartIdle()
    {
        state = State.Idle;
        targetHeight = 0f;
        idleTimer = Random.Range(minIdleTime, maxIdleTime);
        animator.SetBool("isWalking", false);
    }

    void StartTrip()
    {
        if (!PickTrip(false, out bool fly))
        {
            idleTimer = 1f;
            return;
        }

        Face(target.x - rb.position.x);

        if (fly)
        {
            state = State.TakingOff;
            targetHeight = flyHeight;
            col.enabled = false;                           // above the obstacles now
            animator.SetBool("isWalking", false);
            animator.SetBool("isFlying", true);
        }
        else
        {
            state = State.Walking;
            ResetStuckCheck();
            animator.SetBool("isWalking", true);
        }
    }

    void ResetStuckCheck()
    {
        stuckTimer = 0f;
        lastCheckPos = rb.position;
    }

    // Picks a point in the area. Long trips are flown (landing spot must be clear),
    // short trips are walked (path must be clear).
    bool PickTrip(bool walkOnly, out bool fly)
    {
        fly = false;
        Bounds b = wanderArea.bounds;

        for (int i = 0; i < maxPickAttempts; i++)
        {
            Vector2 p = new Vector2(
                Random.Range(b.min.x, b.max.x),
                Random.Range(b.min.y, b.max.y));

            if (!wanderArea.OverlapPoint(p)) continue;

            float dist = Vector2.Distance(rb.position, p);

            if (dist > flyDistanceThreshold)
            {
                if (walkOnly) continue;
                if (LandingBlocked(p)) continue;
                target = p;
                fly = true;
                return true;
            }

            if (PathBlocked(p)) continue;
            target = p;
            return true;
        }
        return false;
    }

    bool LandingBlocked(Vector2 p)
    {
        int count = Physics2D.OverlapCircle(p, bodyRadius, filter, overlaps);
        for (int i = 0; i < count; i++)
        {
            Collider2D c = overlaps[i];
            if (c == col || c == wanderArea) continue;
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