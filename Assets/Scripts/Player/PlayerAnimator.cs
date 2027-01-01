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

    [Header("Landing")]
    [Tooltip("Fall speed needed to play the Land animation. ~15 is a drop of about one tile.")]
    [SerializeField] private float minLandFallSpeed = 15f;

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
    private static readonly int OnWallHash = Animator.StringToHash("OnWall");

    private const int SlimeLayer = 1;

    private Animator _anim;
    private SpriteRenderer _sprite;
    private int _moveMode;
    private bool _wasGrounded = true;
    private bool _wasCarrying = true;
    private float _peakFallSpeed;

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

        // carry -> not carry = he was just thrown
        if (_wasCarrying && !carrying && grounded)
            _anim.SetTrigger(ThrowHash);
        _wasCarrying = carrying;

        bool charging = carrying && grounded && player.ThrowChargeRatio > 0f;

        _anim.SetBool(GroundedHash, grounded);
        _anim.SetInteger(MoveModeHash, _moveMode);
        _anim.SetFloat(VelocityYHash, vel.y);
        _anim.SetBool(ChargingHash, charging);
        _anim.SetBool(OnWallHash, wallSliding);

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

    private void UpdateLanding(bool grounded, float velY)
    {
        if (!grounded)
        {
            _peakFallSpeed = Mathf.Max(_peakFallSpeed, -velY);
            if (_wasGrounded) _anim.ResetTrigger(LandHash); // no stale triggers
        }
        else if (!_wasGrounded)
        {
            if (_peakFallSpeed >= minLandFallSpeed) _anim.SetTrigger(LandHash);
            _peakFallSpeed = 0f;
        }
        _wasGrounded = grounded;
    }
}