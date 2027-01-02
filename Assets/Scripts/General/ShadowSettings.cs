using UnityEngine;

// One of these in the scene controls every SpriteDropShadow at once.
// Change the values while the game runs to see all shadows move together.
// If the scene has none, shadows fall back to the defaults below.
public class ShadowSettings : MonoBehaviour
{
    public static ShadowSettings Instance { get; private set; }

    [Tooltip("Direction the shadow falls, in degrees. 0 = right, -90 = down, -45 = down and to the right.")]
    public float lightAngle = -45f;

    [Tooltip("How far the shadow sits from the sprite, in PIXELS. Whole pixels keep it crisp.")]
    public float distancePixels = 3f;

    public Color shadowColor = Color.black;

    [Range(0f, 1f)] public float opacity = 0.6f;

    [Header("Sorting")]
    [Tooltip("Order In Layer for shadows of objects that tick 'Use Fixed Order' (player, builder, npcs, enemies). " +
             "Put it above your decorations and below your ground.")]
    public int fixedSortingOrder = 14;

    public static int FixedOrder => Instance != null ? Instance.fixedSortingOrder : 0;

    public static float Angle => Instance != null ? Instance.lightAngle : -45f;
    public static float Distance => Instance != null ? Instance.distancePixels : 3f;
    public static Color ShadowColor => Instance != null ? Instance.shadowColor : Color.black;
    public static float Opacity => Instance != null ? Instance.opacity : 0.6f;

    private void Awake() => Instance = this;
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
