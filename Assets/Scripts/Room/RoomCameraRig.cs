using UnityEngine;
using Unity.Cinemachine;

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

    private CinemachineCamera _vcam;
    private CinemachineConfiner2D _confiner;

    private void Awake() => CacheComponents();

    private void CacheComponents()
    {
        if (_vcam == null) _vcam = GetComponent<CinemachineCamera>();
        if (_confiner == null) _confiner = GetComponent<CinemachineConfiner2D>();
    }

    // Follow / tracking is whatever you set on the vcam in the Inspector - this never touches it.
    public void EnterRoom(RoomBounds room)
    {
        CacheComponents();

        if (_confiner != null)
        {
            _confiner.BoundingShape2D = room.Box;

            var oversize = _confiner.OversizeWindow;
            oversize.Enabled = true; // room smaller than the view -> camera centers on it
            _confiner.OversizeWindow = oversize;

            _confiner.InvalidateBoundingShapeCache();
        }

        FitZoom(room.WorldBounds);
        _vcam.PreviousStateIsValid = false;
    }

    private void FitZoom(Bounds b)
    {
        float sw = Screen.width;
        float sh = Screen.height;

        float needW = sw / (pixelsPerUnit * b.size.x); // scale where the room fills the view width
        float needH = sh / (pixelsPerUnit * b.size.y); // scale where the room fills the view height

        float contain = Mathf.Min(needW, needH); // whole room just fits
        float cover   = Mathf.Max(needW, needH); // short side just fills (long rooms)

        int lo = Mathf.Min(zoomedOutScale, zoomedInScale);
        int hi = Mathf.Max(zoomedOutScale, zoomedInScale);

        // fits within the zoom range -> show the whole room; too big -> zoom to its short side and let it scroll
        float wanted = contain >= lo ? contain : cover;

        // round toward MORE zoom ("one step in") so the view never goes outside the room
        int scale = Mathf.Clamp(Mathf.CeilToInt(wanted - 0.001f), lo, hi);

        _vcam.Lens.OrthographicSize = sh / (scale * pixelsPerUnit) * 0.5f;
    }
}