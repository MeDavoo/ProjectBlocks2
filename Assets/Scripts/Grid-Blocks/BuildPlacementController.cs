using UnityEngine;
using UnityEngine.InputSystem;

public class BuildPlacementController : MonoBehaviour
{
    [SerializeField] private Camera builderCamera;
    [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

    [Tooltip("Layers considered 'solid' for placement. Must include your ground/environment " +
             "collider layer AND the layer placed blocks live on, so blocks can't stack on each other either.")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("Shrinks the overlap check box by this much on each side, in world units. " +
             "Prevents false 'blocked' results when a block is placed exactly flush against " +
             "a neighboring tile/block (floating point precision makes touching edges sometimes " +
             "read as a tiny overlap). Start small - 0.02 to 0.05 is usually plenty.")]
    [SerializeField] private float overlapShrink = 0.03f;

    private BlockDefinition _selected;
    private GameObject _ghost;
    private SpriteRenderer[] _ghostRenderers;

    // debug only - lets you SEE the check box in the Scene view while testing
    private Bounds _lastCheckBounds;
    private bool _lastBlocked;

    public void BeginPlacement(BlockDefinition def)
    {
        CancelPlacement();
        _selected = def;
        _ghost = Instantiate(def.worldPrefab);
        PrepGhostVisual(_ghost);
    }

    private void Update()
    {
        if (_selected == null || _ghost == null) return;

        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        mouseScreen.z = Mathf.Abs(builderCamera.transform.position.z);
        Vector3 mouseWorld = builderCamera.ScreenToWorldPoint(mouseScreen);

        Vector3Int originCell = GridManager.Instance.WorldToCell(mouseWorld);
        Vector2 targetPos = GridManager.Instance.CellToWorld(originCell);
        _ghost.transform.position = targetPos;

        // box matches the block's ACTUAL sprite bounds, not a hand-maintained footprint array -
        // this is what fixes red/green showing up in the wrong spot
        Bounds checkBounds = GetSpriteBounds(_ghost);

        // shrink slightly so blocks flush against a neighbor don't false-positive as blocked
        Vector2 shrunkSize = (Vector2)checkBounds.size - Vector2.one * (overlapShrink * 2f);
        shrunkSize.x = Mathf.Max(shrunkSize.x, 0.01f);
        shrunkSize.y = Mathf.Max(shrunkSize.y, 0.01f);

        bool blocked = Physics2D.OverlapBox(checkBounds.center, shrunkSize, 0f, obstacleMask) != null;
        bool valid = !blocked;

        _lastCheckBounds = new Bounds(checkBounds.center, shrunkSize);
        _lastBlocked = blocked;

        TintGhost(valid ? validColor : invalidColor);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (valid) TryPlace(targetPos);
            else Debug.Log("Can't place here — something's in the way");
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
            CancelPlacement();
    }

    private void TryPlace(Vector2 worldPos)
    {
        if (!BuilderPowerController.Instance.TrySpend(_selected.powerCost))
        {
            Debug.Log("Not enough power");
            return;
        }

        var placed = Instantiate(_selected.worldPrefab, worldPos, Quaternion.identity);
        var pb = placed.AddComponent<PlacedBlock>();
        pb.definition = _selected;
        // placed.layer must already be set on the prefab to a layer included in obstacleMask,
        // so future placements correctly detect and avoid overlapping this block

        BlockQueueManager.Instance.ConsumeCurrent();

        CancelPlacement();
    }

    private void CancelPlacement()
    {
        if (_ghost != null) Destroy(_ghost);
        _ghost = null;
        _selected = null;
        _ghostRenderers = null;
    }

    private void PrepGhostVisual(GameObject ghost)
    {
        // disabled so the ghost never physically collides AND never counts toward its own overlap check
        foreach (var col in ghost.GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        _ghostRenderers = ghost.GetComponentsInChildren<SpriteRenderer>();
    }

    private void TintGhost(Color c)
    {
        if (_ghostRenderers == null) return;
        foreach (var sr in _ghostRenderers)
            sr.color = c;
    }

    // combined world-space bounds of every sprite on the block -
    // this IS the box that gets overlap-tested, so it always matches what you see
    private Bounds GetSpriteBounds(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<SpriteRenderer>();
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // Scene-view only, purely for debugging. Wireframe box shows exactly
    // what area is being tested and what color result it got.
    private void OnDrawGizmos()
    {
        if (_ghost == null) return;
        Gizmos.color = _lastBlocked ? Color.red : Color.green;
        Gizmos.DrawWireCube(_lastCheckBounds.center, _lastCheckBounds.size);
    }
}