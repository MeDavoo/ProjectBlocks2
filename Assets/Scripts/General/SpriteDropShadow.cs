using UnityEngine;

// Add to any object with a SpriteRenderer to give it a black drop shadow.
// It makes a hidden child that copies the sprite every frame (so it follows
// animations and flips) and draws it offset and behind. Only objects that have
// this component get a shadow.
// runs after everything else (including BuilderAnimator, which turns the sprite in LateUpdate),
// so the shadow copies the final rotation of this frame instead of last frame's
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteDropShadow : MonoBehaviour
{
    [Header("Override (leave off to use the scene's ShadowSettings)")]
    [SerializeField] private bool overrideSettings = false;
    [SerializeField] private float angle = -45f;
    [SerializeField] private float distancePixels = 3f;
    [SerializeField, Range(0f, 1f)] private float opacity = 0.6f;

        [Tooltip("OFF (decorations): the shadow sits one step behind its own sprite. " +
             "ON (player, builder, npcs, enemies): the shadow uses ShadowSettings' Fixed Sorting Order, " +
             "so it draws under the ground even though the character itself is far above it.")]
    [SerializeField] private bool useFixedOrder = false;

    [Tooltip("Only when Use Fixed Order is OFF: how many sorting steps behind the sprite.")]
    [SerializeField] private int orderBehind = 1;

    private SpriteRenderer _source;
    private SpriteRenderer _shadow;
    private Transform _shadowTf;

    private void Awake()
    {
        _source = GetComponent<SpriteRenderer>();

        var go = new GameObject("Shadow");
        _shadowTf = go.transform;
        _shadowTf.SetParent(transform, false);
        _shadow = go.AddComponent<SpriteRenderer>();
        _shadow.sharedMaterial = _source.sharedMaterial;
    }

    private void LateUpdate()
    {
        bool visible = _source.enabled && _source.sprite != null;
        _shadow.enabled = visible;
        if (!visible) return;

        _shadow.sprite = _source.sprite;
        _shadow.flipX = _source.flipX;
        _shadow.flipY = _source.flipY;
        _shadow.sortingLayerID = _source.sortingLayerID;
        _shadow.sortingOrder = useFixedOrder
            ? ShadowSettings.FixedOrder
            : _source.sortingOrder - orderBehind;

        float a = overrideSettings ? angle : ShadowSettings.Angle;
        float dist = overrideSettings ? distancePixels : ShadowSettings.Distance;
        float op = overrideSettings ? opacity : ShadowSettings.Opacity;

        Color c = overrideSettings ? Color.black : ShadowSettings.ShadowColor;
        c.a = op;
        _shadow.color = c;

        // whole pixels so the shadow stays crisp against the pixel art
        float unitsPerPixel = 1f / _source.sprite.pixelsPerUnit;
        float rad = a * Mathf.Deg2Rad;
        Vector2 px = new Vector2(Mathf.Round(Mathf.Cos(rad) * dist), Mathf.Round(Mathf.Sin(rad) * dist));

        // world-space offset: stays toward the light even if the object is rotated
        _shadowTf.position = transform.position + (Vector3)(px * unitsPerPixel);
        // always match the sprite's turn, so a rotated sprite gets a matching silhouette.
        // Only the OFFSET stays fixed toward the light. (Not rotating = identity = same as before.)
        _shadowTf.rotation = transform.rotation;
    }
}
