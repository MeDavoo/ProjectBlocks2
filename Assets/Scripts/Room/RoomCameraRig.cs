using UnityEngine;
using Unity.Cinemachine;

// Zooms and frames the camera for whichever room it is in.
//   locked shot - Follow and Confiner are switched off and the camera sits at the room's center.
//                 Nothing moves, so there is nothing to jitter.
//   follow shot - the camera follows the player, confined to the room. An axis that (nearly) fits
//                 is pinned to the center so it can't jitter either.
[RequireComponent(typeof(CinemachineCamera))]
public class RoomCameraRig : MonoBehaviour
{
    [Header("Zoom limits (pixel scale = screen pixels per sprite pixel)")]
    [Tooltip("Most zoomed OUT. 1 = 120x67.5 tiles, 2 = 60x33.75, 3 = 40x22.5 (1080p, 16 PPU).")]
    [SerializeField, Min(1)] private int zoomedOutScale = 2;
    [Tooltip("Most zoomed IN. 4 = 30x16.9 tiles, 5 = 24x13.5, 6 = 20x11.25, 8 = 15x8.4.")]
    [SerializeField, Min(1)] private int zoomedInScale = 6;

    [Tooltip("Same as the Pixel Perfect Camera's Assets Pixels Per Unit.")]
    [SerializeField] private float pixelsPerUnit = 16f;

    [Header("Fixed shots")]
    [Tooltip("Auto rooms: if the room is within this many world units of the view size (both axes) the camera locks " +
             "and centers. Also pins a single axis that nearly fits.")]
    [SerializeField] private float fixedTolerance = 1f;
    [Tooltip("Camera Z while locked (match your Follow Offset Z).")]
    [SerializeField] private float fixedShotZ = -10f;

    private CinemachineCamera _vcam;
    private CinemachineConfiner2D _confiner;
    private CinemachineFollow _follow;
    private BoxCollider2D _shape; // runtime confiner shape, so a near-fit axis can be pinned

    private void Awake() => CacheComponents();

    private void CacheComponents()
    {
        if (_vcam == null) _vcam = GetComponent<CinemachineCamera>();
        if (_confiner == null) _confiner = GetComponent<CinemachineConfiner2D>();
        if (_follow == null) _follow = GetComponent<CinemachineFollow>();
    }

    public void EnterRoom(RoomBounds room)
    {
        CacheComponents();
        Bounds b = room.WorldBounds;

        int scale = ComputeScale(b);
        float viewH = Screen.height / (scale * pixelsPerUnit);
        float viewW = Screen.width / (scale * pixelsPerUnit);
        _vcam.Lens.OrthographicSize = viewH * 0.5f;

        // editor preview only shows the zoom and the room outline
        if (!Application.isPlaying)
        {
            if (_confiner != null)
            {
                _confiner.BoundingShape2D = room.Box;
                _confiner.InvalidateBoundingShapeCache();
            }
            return;
        }

        float slackX = b.size.x - viewW; // how much bigger the room is than the view
        float slackY = b.size.y - viewH;

        bool locked = room.CameraMode switch
        {
            RoomCameraMode.Fixed  => true,
            RoomCameraMode.Follow => false,
            _ => slackX <= fixedTolerance && slackY <= fixedTolerance
        };
        if (_follow == null) locked = true; // nothing to follow (e.g. the Builder camera)

        if (locked)
        {
            if (_follow != null) _follow.enabled = false;
            if (_confiner != null) _confiner.enabled = false;
            transform.position = new Vector3(b.center.x, b.center.y, fixedShotZ);
        }
        else
        {
            _follow.enabled = true;
            SetFollowShape(b, viewW, viewH);
        }

        _vcam.PreviousStateIsValid = false; // hard cut, no damping from the last room
    }

    // whole room if it fits the zoom range, otherwise the short side fills the view (long rooms scroll).
    // Rounds toward MORE zoom so the view never goes outside the room
    private int ComputeScale(Bounds b)
    {
        float needW = Screen.width / (pixelsPerUnit * b.size.x);
        float needH = Screen.height / (pixelsPerUnit * b.size.y);

        float contain = Mathf.Min(needW, needH);
        float cover = Mathf.Max(needW, needH);

        int lo = Mathf.Min(zoomedOutScale, zoomedInScale);
        int hi = Mathf.Max(zoomedOutScale, zoomedInScale);

        float wanted = contain >= lo ? contain : cover;
        return Mathf.Clamp(Mathf.CeilToInt(wanted - 0.001f), lo, hi);
    }

    private void SetFollowShape(Bounds b, float viewW, float viewH)
    {
        if (_confiner == null) return;

        if (_shape == null)
        {
            var go = new GameObject($"{name}_ConfinerShape");
            go.layer = 2; // Ignore Raycast, so it never interferes with other physics checks
            go.hideFlags = HideFlags.HideInHierarchy;
            _shape = go.AddComponent<BoxCollider2D>();
            _shape.isTrigger = true;
        }

        // an axis that (almost) fits gets shrunk to half the view, so the confiner centers the
        // camera on that axis instead of jittering with ~0 room to move
        Vector2 size = b.size;
        if (size.x - viewW <= fixedTolerance) size.x = Mathf.Min(size.x, viewW * 0.5f);
        if (size.y - viewH <= fixedTolerance) size.y = Mathf.Min(size.y, viewH * 0.5f);

        _shape.transform.position = b.center;
        _shape.size = size;

        _confiner.enabled = true;
        _confiner.BoundingShape2D = _shape;

        var oversize = _confiner.OversizeWindow;
        oversize.Enabled = true;
        _confiner.OversizeWindow = oversize;

        _confiner.InvalidateBoundingShapeCache();
    }
}
