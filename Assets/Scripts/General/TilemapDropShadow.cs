using UnityEngine;
using UnityEngine.Tilemaps;

// Add to a Tilemap (decor, plants, etc.) to give every tile in it a drop shadow.
// Tiles are not separate sprites, so this builds a hidden copy of the whole
// tilemap, tinted black and offset, drawn behind. Copied once when the scene starts;
// call Refresh() if you change the tiles while playing.
[RequireComponent(typeof(Tilemap), typeof(TilemapRenderer))]
public class TilemapDropShadow : MonoBehaviour
{
    [Tooltip("OFF: the shadow sits this many steps behind the tilemap. ON: it uses ShadowSettings' Fixed Sorting Order.")]
    [SerializeField] private bool useFixedOrder = false;
    [SerializeField] private int orderBehind = 1;

    [Header("Pixels per unit (used to keep the offset whole pixels)")]
    [SerializeField] private float pixelsPerUnit = 16f;

    private Tilemap _source;
    private TilemapRenderer _sourceRenderer;
    private Tilemap _shadow;
    private TilemapRenderer _shadowRenderer;

    private void Awake()
    {
        _source = GetComponent<Tilemap>();
        _sourceRenderer = GetComponent<TilemapRenderer>();

        var go = new GameObject("TilemapShadow");
        go.transform.SetParent(transform, false);
        _shadow = go.AddComponent<Tilemap>();
        _shadowRenderer = go.AddComponent<TilemapRenderer>();
        _shadowRenderer.sharedMaterial = _sourceRenderer.sharedMaterial;
        _shadowRenderer.mode = _sourceRenderer.mode;

        Refresh();
    }

    // re-copies every tile from the source tilemap
    public void Refresh()
    {
        _shadow.ClearAllTiles();
        _source.CompressBounds();
        BoundsInt b = _source.cellBounds;
        TileBase[] tiles = _source.GetTilesBlock(b);
        _shadow.SetTilesBlock(b, tiles);
        _shadow.RefreshAllTiles();
    }

    private void LateUpdate()
    {
        _shadowRenderer.enabled = _sourceRenderer.enabled;
        _shadowRenderer.sortingLayerID = _sourceRenderer.sortingLayerID;
        _shadowRenderer.sortingOrder = useFixedOrder
            ? ShadowSettings.FixedOrder
            : _sourceRenderer.sortingOrder - orderBehind;

        Color c = ShadowSettings.ShadowColor;
        c.a = ShadowSettings.Opacity;
        _shadow.color = c;

        float rad = ShadowSettings.Angle * Mathf.Deg2Rad;
        float dist = ShadowSettings.Distance;
        Vector2 px = new Vector2(Mathf.Round(Mathf.Cos(rad) * dist), Mathf.Round(Mathf.Sin(rad) * dist));
        _shadow.transform.position = transform.position + (Vector3)(px / pixelsPerUnit);
    }
}
