using UnityEngine;

// Animates the Builder (slime). Put this on a child of the Builder called "Visual" that
// has the Animator and the SpriteRenderer (same setup as the Player's Visual).
//
//   carried  -> sprite hidden by PlayerAnimator, Animator sits in Idle
//   flying   -> Thrown clip, turned to point along his flight direction like an arrow
//   lands    -> Land clip, played once, turned to match the surface he hit
//   stuck    -> Idle, or Move while crawling (flipped to the crawl direction)
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class BuilderAnimator : MonoBehaviour
{
    // which surface the Land clip was DRAWN for
    public enum ArtSurface { Floor, WallOnRight, WallOnLeft, Ceiling }

    [SerializeField] private BuilderController builder;

    [Header("Thrown")]
    [Tooltip("Added to the flight angle. 0 = the Thrown art is drawn pointing RIGHT.")]
    [SerializeField] private float thrownAngleOffset = 0f;
    [Tooltip("When flying left the turned sprite would be upside down, so flip it vertically.")]
    [SerializeField] private bool flipWhenGoingLeft = true;

    [Header("Land")]
    [Tooltip("Exact name of your Land STATE in the Animator.")]
    [SerializeField] private string landStateName = "Land";
    [Tooltip("The surface your Land art was drawn hitting. Yours: a wall on the right.")]
    [SerializeField] private ArtSurface landArtSurface = ArtSurface.WallOnRight;

    private static readonly int CarriedHash  = Animator.StringToHash("Carried");
    private static readonly int FlyingHash   = Animator.StringToHash("Flying");
    private static readonly int CrawlingHash = Animator.StringToHash("Crawling");
    private static readonly int LandHash     = Animator.StringToHash("Land");

    private Animator _anim;
    private SpriteRenderer _sprite;
    private bool _wasStuck;
    private float _flyAngle;

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        _sprite = GetComponent<SpriteRenderer>();
        if (builder == null) builder = GetComponentInParent<BuilderController>();
    }

    private void Update()
    {
        bool carried = builder.IsCarried;
        bool stuck = builder.IsStuck;
        bool flying = !carried && !stuck;

        // the moment he glues onto something = he just landed
        if (stuck && !_wasStuck) _anim.SetTrigger(LandHash);
        if (!stuck) _anim.ResetTrigger(LandHash);
        _wasStuck = stuck;

        _anim.SetBool(CarriedHash, carried);
        _anim.SetBool(FlyingHash, flying);
        _anim.SetBool(CrawlingHash, builder.IsCrawling);

        // crawling: face the way he is crawling (in his own surface-relative left/right)
        if (stuck && builder.IsCrawling) _sprite.flipX = builder.CrawlDirection < 0f;
        else if (!stuck) _sprite.flipX = false;

        if (!flying) _sprite.flipY = false;
    }

    // after the Animator has picked this frame's state
    private void LateUpdate()
    {
        if (builder.IsCarried)
        {
            transform.localRotation = Quaternion.identity;
            return;
        }

        if (!builder.IsStuck)
        {
            // arrow: point along the flight direction
            Vector2 v = builder.Velocity;
            if (v.sqrMagnitude > 0.01f) _flyAngle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

            transform.rotation = Quaternion.Euler(0f, 0f, _flyAngle + thrownAngleOffset);
            _sprite.flipY = flipWhenGoingLeft && Mathf.Abs(_flyAngle) > 90f;
            return;
        }

        // stuck: the Builder already rotates so "up" points away from the surface, which is right
        // for Idle and Move (drawn on a floor). The Land art was drawn for another surface, so
        // it gets an extra turn to match.
        transform.localRotation = IsInState(landStateName)
            ? Quaternion.Euler(0f, 0f, -ArtSurfaceAngle(landArtSurface))
            : Quaternion.identity;
    }

    private bool IsInState(string stateName)
    {
        // CURRENT state only: the sprite on screen still belongs to it while a blend runs, so the
        // extra turn must stay on until the state really changes (otherwise the last Land frame
        // flashes upright for a moment when Land hands over to Idle)
        return _anim.GetCurrentAnimatorStateInfo(0).IsName(stateName);
    }

    // the Builder's own rotation when stuck on that kind of surface
    private static float ArtSurfaceAngle(ArtSurface s)
    {
        switch (s)
        {
            case ArtSurface.WallOnRight: return 90f;
            case ArtSurface.WallOnLeft:  return -90f;
            case ArtSurface.Ceiling:     return 180f;
            default:                     return 0f;
        }
    }
}
