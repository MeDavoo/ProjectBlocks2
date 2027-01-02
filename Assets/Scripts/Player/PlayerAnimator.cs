using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private PlayerController player;

    [Header("Locomotion (maxSpeed is 12, sprint is 18)")]
    [SerializeField] private float walkThreshold = 0.1f;

    [Tooltip("Counts as running above this multiple of Max Speed (sprint is 1.5x).")]
    [SerializeField] private float runStartRatio = 1.1f;
    [SerializeField] private float runStopRatio = 1.05f;

    [Header("Falling (speeds, units/sec downward)")]
    [Tooltip("Downward speed where the looping Fall animation starts. Set it a little under your player's Max Fall Speed, " +
             "so it kicks in when he reaches full speed. Below it he holds the first frame.")]
    [SerializeField] private float fastFallSpeed = 25f;

    [Header("Ground flicker filter")]
    [Tooltip("Ignore the ground check dropping out for less than this many seconds (a tile seam or slope can make it blink for a frame). " +
             "Jumping off the ground is not delayed.")]
    [SerializeField] private float groundedGrace = 0.06f;

    [Header("Landing")]
    [Tooltip("He must have been in the air at least this long for a Land to play. Stops Land firing while running on flat ground.")]
    [SerializeField] private float minLandAirTime = 0.12f;
    [Tooltip("Every landing plays Land, except hard ones: hit the ground at this speed or faster to play LongLand instead. " +
             "Needs Use Long Land ticked, otherwise hard landings just play Land too.")]
    [SerializeField] private float hardLandSpeed = 25f;
    [SerializeField] private bool useLongLand = false;
    [Tooltip("Seconds the player can't move, jump or throw after a hard landing. Match it to your LongLand animation length.")]
    [SerializeField] private float longLandFreezeTime = 1f;

    [Header("Builder")]
    [Tooltip("The Builder's own sprite - hidden while he is painted onto the Player's head.")]
    [SerializeField] private SpriteRenderer builderSprite;

    [Tooltip("Tick if your wall slide art has the character FACING the wall when the sprite faces right.")]
    [SerializeField] private bool wallSlideFacesWall = true;

    private static readonly int GroundedHash  = Animator.StringToHash("Grounded");
    private static readonly int MoveModeHash  = Animator.StringToHash("MoveMode");
    private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
    private static readonly int ChargingHash  = Animator.StringToHash("Charging");
    private static readonly int ThrowHash     = Animator.StringToHash("Throw");
    private static readonly int LandHash      = Animator.StringToHash("Land");
    private static readonly int LongLandHash  = Animator.StringToHash("LongLand");
    private static readonly int OnWallHash    = Animator.StringToHash("OnWall");
    private static readonly int LongFallHash  = Animator.StringToHash("LongFall");

    private const int SlimeLayer = 1;

    private Animator _anim;
    private SpriteRenderer _sprite;
    private int _moveMode;
    private bool _wasGrounded = true;
    private bool _wasCarrying = true;
    private float _peakFallSpeed;
    private float _airTime; // seconds since the ground check last said grounded
    private bool _fastFalling; // latched once fastFallSpeed is reached, cleared on ground / wall / going up

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        _sprite = GetComponent<SpriteRenderer>();
        if (player == null) player = GetComponentInParent<PlayerController>();
    }

    private void Update()
    {
        Vector2 vel = player.Velocity;
        bool grounded = player.IsGrounded;
        bool carrying = player.IsCarryingBuilder;

        bool wallSliding = player.IsWallSliding;
        bool faceLeft = wallSliding
            ? (wallSlideFacesWall ? player.WallDirection < 0 : player.WallDirection > 0)
            : player.FacingDirection < 0;
        _sprite.flipX = faceLeft;

        UpdateMoveMode(Mathf.Abs(vel.x));
        UpdateLanding(grounded, vel.y);
        UpdateFastFall(grounded, wallSliding, vel.y);

        // the Animator sees "grounded" through a short grace period so a one-frame blink doesn't flash Fall
        bool animGrounded = grounded || (_airTime < groundedGrace && vel.y < 1f);
        UpdateAirTime(grounded);

        // carry -> not carry = he was just thrown
        if (_wasCarrying && !carrying && grounded)
            _anim.SetTrigger(ThrowHash);
        _wasCarrying = carrying;

        bool charging = player.IsChargingThrow && animGrounded;

        _anim.SetBool(GroundedHash, animGrounded);
        _anim.SetInteger(MoveModeHash, _moveMode);
        _anim.SetFloat(VelocityYHash, vel.y);
        _anim.SetBool(ChargingHash, charging);
        _anim.SetBool(OnWallHash, wallSliding);
        _anim.SetBool(LongFallHash, _fastFalling);

        // slime layer on = slime painted on the head, off = plain player
        _anim.SetLayerWeight(SlimeLayer, carrying ? 1f : 0f);

        if (builderSprite != null)
            builderSprite.enabled = !carrying;
    }

    private void UpdateMoveMode(float speed)
    {
        float runStart = player.MaxSpeed * runStartRatio;
        float runStop  = player.MaxSpeed * runStopRatio;

        if (speed < walkThreshold) _moveMode = 0;
        else if (speed >= runStart) _moveMode = 2;
        else if (_moveMode == 2 && speed >= runStop) _moveMode = 2;
        else _moveMode = 1;
    }

    // latches on at fastFallSpeed so the loop doesn't flicker if speed wobbles around the limit
    private void UpdateFastFall(bool grounded, bool wallSliding, float velY)
    {
        if (grounded || wallSliding || velY > 0f) _fastFalling = false;
        else if (-velY >= fastFallSpeed) _fastFalling = true;
    }

    private void UpdateAirTime(bool grounded)
    {
        _airTime = grounded ? 0f : _airTime + Time.deltaTime;
    }

    private void UpdateLanding(bool grounded, float velY)
    {
        if (!grounded)
        {
            _peakFallSpeed = Mathf.Max(_peakFallSpeed, -velY);
            if (_wasGrounded) { _anim.ResetTrigger(LandHash); _anim.ResetTrigger(LongLandHash); } // no stale triggers
        }
        else if (!_wasGrounded)
        {
            // a real fall, not a one-frame ground-check blink while running on flat ground
            if (_airTime >= minLandAirTime)
            {
                if (useLongLand && _peakFallSpeed >= hardLandSpeed)
                {
                    _anim.SetTrigger(LongLandHash);
                    player.Freeze(longLandFreezeTime);
                }
                else _anim.SetTrigger(LandHash);
            }
            _peakFallSpeed = 0f;
        }
        _wasGrounded = grounded;
    }
}
