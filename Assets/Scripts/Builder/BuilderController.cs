using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// The Builder: a hand that follows the mouse, plus a body with three states.
//   carried - snapped to the Player's carry slot
//   flying  - thrown, simple gravity, glues to the first surface he touches
//   stuck   - kinematic and glued to that surface. Left/right crawl him along its
//             outline (slopes, walls, ceilings, corners). He stays until recalled (C).
[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class BuilderController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlayerController playerController; // for the carry slot

    [Header("Hand")]
    [SerializeField] private Camera builderCamera;
    [SerializeField] private Transform handTransform;
    [SerializeField] private Vector2 mouseOffset = new Vector2(0.5f, -0.5f);

    [Header("Gravity")]
    [SerializeField] private float fallAcceleration = 100f;
    [SerializeField] private float maxFallSpeed = 35f;

    [Header("Stick (Glue)")]
    [Tooltip("ON = he stays stuck until you recall him (C). OFF = old behaviour, he falls off after Stick Time.")]
    [SerializeField] private bool stickUntilRecalled = true;
    [Tooltip("Only used when Stick Until Recalled is OFF: how long he stays stuck, in seconds.")]
    [SerializeField] private float stickTime = 3f;
    [Tooltip("Only used when Stick Until Recalled is OFF: last X seconds before unsticking, IsStickWarning is true.")]
    [SerializeField] private float warningDuration = 1f;

    [Header("Crawl (while stuck)")]
    [Tooltip("How far from a surface his centre sits. 0 = automatic from his capsule. " +
             "Set it to the radius of his VISIBLE sprite so he touches the surface with no gap.")]
    [SerializeField] private float crawlRadius = 0f;
    [SerializeField] private float crawlSpeed = 6f;
    [SerializeField] private Key crawlLeftKey = Key.A;
    [SerializeField] private Key crawlRightKey = Key.D;
    [Tooltip("Gap kept between him and the surface. Never negative - a negative value sinks him INTO the ground and breaks the crawl. " +
             "If the art looks far from the surface, fix the sprite pivot / Visual position instead.")]
    [SerializeField] private float surfaceSkin = 0.02f;
    [Tooltip("How far he looks for a surface to stay glued to. Keep above one step (about 0.15).")]
    [SerializeField] private float glueReach = 0.4f;
    [Tooltip("How far he searches for a surface at the moment he sticks.")]
    [SerializeField] private float stickReach = 0.5f;

    [Header("Collision")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float grounderDistance = 0.1f;
    [SerializeField] private float wallCheckDistance = 0.1f;

    [Header("Recall")]
    [SerializeField] private Key recallKey = Key.C;

    [Header("Hand Images")]
    [SerializeField] private Image handImage;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite clickSprite;
    [SerializeField] private Sprite hoverSprite;
    [Tooltip("Hand shown while a block is picked up and being placed. Leave empty to reuse the click hand.")]
    [SerializeField] private Sprite grabSprite;

    [Header("Death / Recall")]
    [Tooltip("Any collider with this tag recalls the Builder back to the Player's carry slot on touch.")]
    [SerializeField] private string deathTag = "Death";
    [SerializeField] private ParticleSystem deathParticlesPrefab;

    private Rigidbody2D _rb;
    private CapsuleCollider2D _col;
    private Vector2 _frameVelocity;

    private bool _grounded;
    private bool _onWallLeft;
    private bool _onWallRight;
    private bool _onCeiling;

    private bool _isCarried = true;
    private bool _isStuck;
    private bool _canStick = true; // goes false once a timed stick runs out, reset on recall
    private float _stickTimer;
    private bool _inputEnabled = false;

    private float _crawlRadius;                  // circle used for crawl casts, taken from his capsule
    private Vector2 _surfaceNormal = Vector2.up; // points away from the surface he's on

    private bool _isHoveringBuildArea;
    private bool _holdingBlock;

    public bool IsGrounded => _grounded;
    public bool IsCarried => _isCarried;
    public bool IsStuck => _isStuck;
    public bool IsCrawling { get; private set; }
    public Vector2 SurfaceNormal => _surfaceNormal;
    public Vector2 Velocity => _frameVelocity;            // flight velocity (zero while carried or stuck)
    public float CrawlDirection { get; private set; } = 1f; // last crawl direction, +1 or -1, for facing

    // true in the last warningDuration seconds before a timed unstick
    // todo: hook a flashing-red sprite/anim to this once it exists
    public bool IsStickWarning => _isStuck && !stickUntilRecalled && _stickTimer <= warningDuration;

    // for the trajectory preview, so it matches the real physics
    public float FallAcceleration => fallAcceleration;
    public LayerMask GroundLayer => groundLayer;

    private void OnEnable()  { BuildPlacementController.OnSelectionChanged += HandleSelectionChanged; }
    private void OnDisable() { BuildPlacementController.OnSelectionChanged -= HandleSelectionChanged; _holdingBlock = false; }

    private void HandleSelectionChanged(bool selected) => _holdingBlock = selected;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<CapsuleCollider2D>();
        _rb.gravityScale = 0f;
        surfaceSkin = Mathf.Max(0f, surfaceSkin);
        _crawlRadius = crawlRadius > 0f ? crawlRadius : Mathf.Min(_col.size.x, _col.size.y) * 0.5f;

        // The crawl and stick logic measures everything from the object's centre using this circle.
        // If the collider were offset or a different size, the physics body and the circle would
        // disagree: he'd rest on the ground while the circle is still far above it and never stick.
        // So the body is forced to be exactly that circle, centred on the object.
        _col.direction = CapsuleDirection2D.Vertical;
        _col.offset = Vector2.zero;
        _col.size = new Vector2(_crawlRadius * 2f, _crawlRadius * 2f);
    }

    private void Start()
    {
        SnapToCarrySlot();
    }

    private void OnValidate()
    {
        if (surfaceSkin < 0f) surfaceSkin = 0f;
    }

    // Scene view, Builder selected: the circle the crawl physics actually uses.
    // This circle should hug the visible slime - if the art sits away from it, move the art.
    private void OnDrawGizmosSelected()
    {
        var col = GetComponent<CapsuleCollider2D>();
        if (col == null) return;

        float r = crawlRadius > 0f ? crawlRadius : Mathf.Min(col.size.x, col.size.y) * 0.5f;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, r);
    }

    private void Update()
    {
        if (_inputEnabled)
        {
            MoveHandToMouse();
            UpdateHandSprite();
        }

        // recall works whether or not the Builder has focus
        if (!_isCarried && Keyboard.current != null &&
            Keyboard.current[recallKey].wasPressedThisFrame)
        {
            RecallToPlayer();
        }

        // timed unstick - only when Stick Until Recalled is off
        if (_isStuck && !stickUntilRecalled)
        {
            _stickTimer -= Time.deltaTime;
            if (_stickTimer <= 0f) Unstick();
        }

        // later: click-and-drag / placing structures goes here
    }

    private void FixedUpdate()
    {
        if (_isCarried) return;

        if (_isStuck)
        {
            Crawl();
            return;
        }

        // sweep along his path first, so a fast throw can't skip past the seam between two blocks
        if (_canStick && StickAlongPath()) return;

        CheckCollisions();

        if (_canStick && (_grounded || _onWallLeft || _onWallRight || _onCeiling))
        {
            if (StickToSurface()) return;
        }

        HandleGravity();
        ApplyMovement();
    }

    // ── Death / Recall ───────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isCarried) return; // already safe on the Player's back
        if (!other.CompareTag(deathTag)) return;

        Debug.Log("Builder touched a hazard - recalling to Player");

        if (deathParticlesPrefab != null)
            Instantiate(deathParticlesPrefab, transform.position, Quaternion.identity);

        RecallToPlayer();
    }

    // ── Hand ─────────────────────────────────────────────────────────────
    private void MoveHandToMouse()
    {
        if (handTransform == null || builderCamera == null) return;

        Vector3 mouseScreenPos = Mouse.current.position.ReadValue();
        mouseScreenPos.z = Mathf.Abs(builderCamera.transform.position.z);

        Vector3 mouseWorldPos = builderCamera.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = handTransform.position.z;

        handTransform.position = mouseWorldPos + (Vector3)mouseOffset;
    }

    private void UpdateHandSprite()
    {
        if (handImage == null)
            return;

        // holding a block wins over everything else
        if (_holdingBlock)
        {
            handImage.sprite = grabSprite != null ? grabSprite : clickSprite;
            return;
        }

        if (_isHoveringBuildArea)
        {
            handImage.sprite = hoverSprite;
            return;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.isPressed)
        {
            handImage.sprite = clickSprite;
            return;
        }

        handImage.sprite = normalSprite;
    }

    public void SetInputEnabled(bool enabled)
    {
        _inputEnabled = enabled;
    }

    public void SetHoveringBuildArea(bool hovering)
    {
        _isHoveringBuildArea = hovering;
    }

    // ── Flight ───────────────────────────────────────────────────────────
    private void CheckCollisions()
    {
        Physics2D.queriesStartInColliders = false;

        _grounded = Physics2D.CapsuleCast(
            _col.bounds.center, _col.size, _col.direction, 0f,
            Vector2.down, grounderDistance, groundLayer);

        _onCeiling = Physics2D.CapsuleCast(
            _col.bounds.center, _col.size, _col.direction, 0f,
            Vector2.up, grounderDistance, groundLayer);

        _onWallLeft = Physics2D.CapsuleCast(
            _col.bounds.center, _col.size, _col.direction, 0f,
            Vector2.left, wallCheckDistance, groundLayer);

        _onWallRight = Physics2D.CapsuleCast(
            _col.bounds.center, _col.size, _col.direction, 0f,
            Vector2.right, wallCheckDistance, groundLayer);

        Physics2D.queriesStartInColliders = true;
    }

    // gravity - only runs while airborne, sticking handles landing
    private void HandleGravity()
    {
        _frameVelocity.y = Mathf.MoveTowards(_frameVelocity.y, -maxFallSpeed, fallAcceleration * Time.fixedDeltaTime);
    }

    private void ApplyMovement()
    {
        _rb.linearVelocity = _frameVelocity;
    }

    // ── Stick (glue) and crawl ───────────────────────────────────────────
    // finds the nearest surface around him, snaps onto it and freezes him there.
    // returns false if nothing is in reach, so he keeps falling
    private bool StickToSurface()
    {
        Vector2 pos = _rb.position;
        Vector2 flight = _frameVelocity.sqrMagnitude > 0.01f ? _frameVelocity.normalized : Vector2.zero;
        Vector2[] dirs = { flight, Vector2.down, Vector2.left, Vector2.right, Vector2.up };

        RaycastHit2D best = default;
        Vector2 bestDir = Vector2.zero;
        float bestDist = float.MaxValue;

        Physics2D.queriesStartInColliders = false;
        foreach (var d in dirs)
        {
            if (d == Vector2.zero) continue;

            RaycastHit2D hit = Physics2D.CircleCast(pos, _crawlRadius, d, stickReach, groundLayer);
            if (hit.collider != null && hit.distance < bestDist)
            {
                best = hit;
                bestDir = d;
                bestDist = hit.distance;
            }
        }
        Physics2D.queriesStartInColliders = true;

        if (best.collider == null) return false;

        AttachTo(best.normal, pos + bestDir * (best.distance - surfaceSkin));
        return true;
    }

    // sweeps the circle along this step's flight path. If it would touch something he sticks
    // right there, before the physics step can push him into a seam or corner
    private bool StickAlongPath()
    {
        if (_frameVelocity.sqrMagnitude < 0.0001f) return false;

        Vector2 pos = _rb.position;
        Vector2 dir = _frameVelocity.normalized;
        float reach = _frameVelocity.magnitude * Time.fixedDeltaTime + grounderDistance;

        Physics2D.queriesStartInColliders = false;
        RaycastHit2D hit = Physics2D.CircleCast(pos, _crawlRadius, dir, reach, groundLayer);
        Physics2D.queriesStartInColliders = true;

        if (hit.collider == null) return false;

        AttachTo(hit.normal, pos + dir * Mathf.Max(0f, hit.distance - surfaceSkin));
        return true;
    }

    // freezes him onto a surface at the given spot
    private void AttachTo(Vector2 normal, Vector2 position)
    {
        _surfaceNormal = normal;

        _isStuck = true;
        _frameVelocity = Vector2.zero;
        _rb.linearVelocity = Vector2.zero;
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.position = position;
        _rb.rotation = NormalToAngle(normal);

        _stickTimer = stickTime;

        // todo: trigger a stuck/landed animation here if wanted
    }

    // rolls him along whatever he's stuck to, following slopes and corners.
    // +1 input = clockwise around the shape, so on a floor that's right and on a ceiling it's screen-left
    private void Crawl()
    {
        float dir = ReadCrawlInput();
        IsCrawling = dir != 0f;
        if (!IsCrawling) return;
        CrawlDirection = dir;

        Vector2 pos = _rb.position;
        Vector2 n = _surfaceNormal;
        Vector2 t = new Vector2(n.y, -n.x) * dir;
        float step = crawlSpeed * Time.fixedDeltaTime;

        Physics2D.queriesStartInColliders = false;

        // something in the way (inside corner, rising slope): stop at it and turn onto it
        RaycastHit2D ahead = Physics2D.CircleCast(pos, _crawlRadius, t, step + surfaceSkin, groundLayer);
        if (ahead.collider != null)
        {
            pos += t * Mathf.Max(0f, ahead.distance - surfaceSkin);
            n = ahead.normal;
        }
        else
        {
            pos += t * step;
        }

        // stay glued to what's under him: follows slopes and rounds outside corners
        RaycastHit2D glue = Physics2D.CircleCast(pos, _crawlRadius, -n, glueReach, groundLayer);
        bool glued = glue.collider != null;
        if (glued)
        {
            pos += -n * (glue.distance - surfaceSkin);
            n = glue.normal;
        }

        Physics2D.queriesStartInColliders = true;

        if (!glued) return; // lost the surface: hold still instead of falling off

        _surfaceNormal = n;
        _rb.MovePosition(pos);
        _rb.rotation = NormalToAngle(n);
    }

    private float ReadCrawlInput()
    {
        if (!_inputEnabled || Keyboard.current == null) return 0f;

        float d = 0f;
        if (Keyboard.current[crawlLeftKey].isPressed || Keyboard.current[Key.LeftArrow].isPressed) d -= 1f;
        if (Keyboard.current[crawlRightKey].isPressed || Keyboard.current[Key.RightArrow].isPressed) d += 1f;
        return d;
    }

    // rotation that makes his "up" point along the surface normal
    private static float NormalToAngle(Vector2 n) => Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;

    // timed unstick (only reachable when Stick Until Recalled is off)
    private void Unstick()
    {
        _isStuck = false;
        IsCrawling = false;
        _canStick = false; // used up his one stick for this flight
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.rotation = 0f;

        // todo: stop the warning animation here
    }

    // ── Carry / recall / throw ───────────────────────────────────────────
    // brings him home from wherever he is, no-op if already carried
    public void RecallToPlayer()
    {
        if (_isCarried) return;

        SnapToCarrySlot();

        if (!GameManager.IsMultiplayer && gameManager != null)
        {
            gameManager.SetFocus(GameManager.Focus.Player);
        }
    }

    private void SnapToCarrySlot()
    {
        if (playerController == null || playerController.BuilderCarrySlot == null)
        {
            Debug.LogWarning("BuilderController needs a carry slot on the Player - assign Player Controller.", this);
            return;
        }

        _isCarried = true;
        _isStuck = false;
        IsCrawling = false;
        _canStick = true; // recalled - next throw can stick again
        _frameVelocity = Vector2.zero;
        _rb.linearVelocity = Vector2.zero;
        _rb.bodyType = RigidbodyType2D.Kinematic;

        transform.SetParent(playerController.BuilderCarrySlot);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        playerController.SetCarryingBuilder(true);
    }

    // throw hook - gives him a starting velocity, gravity + sticking take over
    public void Launch(Vector2 velocity)
    {
        _isCarried = false;
        _isStuck = false;
        _rb.bodyType = RigidbodyType2D.Dynamic;
        transform.SetParent(null);
        transform.rotation = Quaternion.identity;
        _frameVelocity = velocity;

        if (playerController != null)
            playerController.SetCarryingBuilder(false);
    }
}
