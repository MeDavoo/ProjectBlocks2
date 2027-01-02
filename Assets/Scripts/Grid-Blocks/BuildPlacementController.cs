using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class BuildPlacementController : MonoBehaviour
{
    // fires whenever a block becomes selected for placement (true) or placement ends (false) -
    // build zones can subscribe to this to brighten their grid overlay without a direct reference
    public static event System.Action<bool> OnSelectionChanged;

    // fires when a placed block is sold (position, definition) - hook sounds / animations here later
    public static event System.Action<Vector2, BlockDefinition> OnBlockSold;

    [SerializeField] private Camera builderCamera;
    [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

    [Tooltip("Layers considered 'solid' for placement. Must include your ground/environment " +
             "collider layer AND the layer placed blocks live on, so blocks can't stack on each other either.")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("The ghost's colliders get moved to this layer while previewing, and set to trigger. " +
             "Create a layer for this (e.g. 'GhostPreview') and in Project Settings > Physics2D > " +
             "Layer Collision Matrix, uncheck it against every other layer - this stops the ghost " +
             "from accidentally setting off pickups/hazards/etc while you're aiming it.")]
    [SerializeField] private string ghostLayerName = "GhostPreview";

    [Header("Selling")]
    [Tooltip("Bubbles given back when the last placed block is sold with right-click.")]
    [SerializeField] private int sellRefund = 1;

    // every block placed, oldest first. Only the TOP one (the most recent) can be sold, and it goes
    // back into the queue. Once it is gone, the one placed before it becomes the top, and so on.
    private readonly List<PlacedBlock> _placedStack = new();

    private BlockDefinition _selected;
    private GameObject _ghost;
    private SpriteRenderer[] _ghostRenderers;
    private Collider2D[] _ghostColliders;   // every collider on the ghost (all made triggers)
    private Collider2D[] _testColliders;    // the ones actually used to check if the spot is free

    private ContactFilter2D _filter;
    private readonly List<Collider2D> _overlapResults = new();

    // debug only - lets you SEE what got tested in the Scene view while testing
    private bool _lastBlocked;

    public void BeginPlacement(BlockDefinition def)
    {
        CancelPlacement();
        _selected = def;
        _ghost = Instantiate(def.worldPrefab);
        PrepGhostVisual(_ghost);
        OnSelectionChanged?.Invoke(true);
    }

    // wire the grab button's OnClick() directly to this - pulls whatever
    // block is currently at the front of the queue and starts placing it
    public void GrabCurrentBlockFromQueue()
    {
        var current = BlockQueueManager.Instance.Current;
        if (current == null) return;
        if (!BuilderPowerController.Instance.HasBubble) return; // nothing to spend, don't pick it up

        BeginPlacement(current);
    }

    private void Update()
    {
        if (Mouse.current == null) return;

        // right-click on an already placed block sells it - works with or without a block in hand
        bool soldThisFrame = false;
        if (Mouse.current.rightButton.wasPressedThisFrame && GameManager.BuilderCanBuild)
            soldThisFrame = TrySellBlockUnderMouse();

        if (_selected == null || _ghost == null) return;

        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        mouseScreen.z = Mathf.Abs(builderCamera.transform.position.z);
        Vector3 mouseWorld = builderCamera.ScreenToWorldPoint(mouseScreen);

        Vector3Int originCell = GridManager.Instance.WorldToCell(mouseWorld);
        Vector2 targetPos = GridManager.Instance.CellToWorld(originCell);
        _ghost.transform.position = targetPos;

        bool blocked = CheckGhostOverlap();
        bool valid = !blocked;
        _lastBlocked = blocked;

        TintGhost(valid ? validColor : invalidColor);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (valid) TryPlace(targetPos);
            else Debug.Log("Can't place here — something's in the way");
        }

        // right-click on empty space cancels the block in hand, but not when it just sold one
        if (Mouse.current.rightButton.wasPressedThisFrame && !soldThisFrame)
            CancelPlacement();
    }

    // Right-click on the MOST RECENTLY placed block sells it: refund + it goes back into the queue.
    // Older blocks and the ground ignore the click until the blocks after them are sold,
    // so the queue can't be cheated. Sell B, then A becomes sellable, and so on.
    // The block in hand is the ghost on the ghost layer (not in obstacleMask), so it's ignored too.
    private bool TrySellBlockUnderMouse()
    {
        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        mouseScreen.z = Mathf.Abs(builderCamera.transform.position.z);
        Vector2 mouseWorld = builderCamera.ScreenToWorldPoint(mouseScreen);

        // drop blocks that were destroyed some other way, so the top of the stack is always a real block
        while (_placedStack.Count > 0 && _placedStack[_placedStack.Count - 1] == null)
            _placedStack.RemoveAt(_placedStack.Count - 1);
        if (_placedStack.Count == 0) return false;

        PlacedBlock top = _placedStack[_placedStack.Count - 1];

        Collider2D[] hits = Physics2D.OverlapPointAll(mouseWorld, obstacleMask);
        foreach (var hit in hits)
        {
            var placed = hit.GetComponentInParent<PlacedBlock>();
            if (placed == null || placed != top) continue; // only the most recently placed block

            BuilderPowerController.Instance.AddBubbles(sellRefund);

            // the sold block goes to the front of the queue and becomes the current block, and the hand
            // grabs it straight away so it can be moved. If a block was already in hand it slides back
            // one place in the queue (it is not lost) and the hand swaps to the sold block.
            BlockDefinition soldDef = placed.definition;
            BlockQueueManager.Instance.ReturnBlock(soldDef);

            OnBlockSold?.Invoke(placed.transform.position, placed.definition);
            Destroy(placed.gameObject);
            _placedStack.RemoveAt(_placedStack.Count - 1);

            BeginPlacement(soldDef); // right-click once = pick it up again; right-click again on empty space = let go
            return true;
        }

        return false;
    }

    // tests the ghost's ACTUAL collider shapes against obstacleMask - handles
    // L-shapes, holes, anything, since it's real polygon-vs-polygon detection,
    // not a bounding box
    private bool CheckGhostOverlap()
    {
        if (_testColliders == null || _testColliders.Length == 0) return false;

        _filter.SetLayerMask(obstacleMask);
        _filter.useTriggers = true;

        foreach (var col in _testColliders)
        {
            _overlapResults.Clear();
            int count = Physics2D.OverlapCollider(col, _filter, _overlapResults);
            if (count > 0) return true;
        }

        return false;
    }

    private void TryPlace(Vector2 worldPos)
    {
        if (!BuilderPowerController.Instance.TrySpendBubble())
        {
            Debug.Log("No bubbles left");
            return;
        }

        var placed = Instantiate(_selected.worldPrefab, worldPos, Quaternion.identity);
        var pb = placed.AddComponent<PlacedBlock>();
        pb.definition = _selected;
        _placedStack.Add(pb);
        // placed.layer/isTrigger are whatever the prefab was authored with (solid, correct
        // gameplay layer) - only the GHOST gets temporarily switched to trigger/preview layer

        if (_selected.isCheckpointBlock && CheckpointManager.Instance != null)
            CheckpointManager.Instance.SetCheckpoint(worldPos);

        BlockQueueManager.Instance.ConsumeCurrent();

        CancelPlacement();
    }

    // called externally (e.g. GameManager on Tab/focus switch in solo mode) to
    // unselect a block the same way right-click does, without exposing internals
    public void CancelSelection()
    {
        CancelPlacement();
    }

    private void CancelPlacement()
    {
        bool wasSelecting = _ghost != null;

        if (_ghost != null) Destroy(_ghost);
        _ghost = null;
        _selected = null;
        _ghostRenderers = null;
        _ghostColliders = null;
        _testColliders = null;

        if (wasSelecting) OnSelectionChanged?.Invoke(false);
    }

    private void PrepGhostVisual(GameObject ghost)
    {
        _ghostColliders = ghost.GetComponentsInChildren<Collider2D>();

        int ghostLayer = LayerMask.NameToLayer(ghostLayerName);
        if (ghostLayer == -1)
            Debug.LogWarning($"BuildPlacementController: layer '{ghostLayerName}' doesn't exist. " +
                              "Create it in Project Settings > Tags and Layers, and exclude it from " +
                              "every other layer in the Physics2D Layer Collision Matrix.");

        foreach (var col in _ghostColliders)
        {
            // trigger + dedicated layer = ghost never physically pushes anything and never
            // sets off pickups/hazards, but stays enabled so OverlapCollider can still read its shape
            col.isTrigger = true;
            if (ghostLayer != -1) col.gameObject.layer = ghostLayer;
        }

        // If the block has PlacementCollider children (slightly smaller boxes), ONLY those decide
        // whether the spot is free. The full-size solid collider exactly touches neighbouring
        // ground, and touching counts as overlapping, so testing it makes blocks refuse to
        // place next to walls and floors. No PlacementColliders = test everything, as before.
        var placement = ghost.GetComponentsInChildren<PlacementCollider>();
        if (placement.Length > 0)
        {
            _testColliders = new Collider2D[placement.Length];
            for (int i = 0; i < placement.Length; i++)
                _testColliders[i] = placement[i].GetComponent<Collider2D>();
        }
        else
        {
            _testColliders = _ghostColliders;
        }

        _ghostRenderers = ghost.GetComponentsInChildren<SpriteRenderer>();
    }

    private void TintGhost(Color c)
    {
        if (_ghostRenderers == null) return;
        foreach (var sr in _ghostRenderers)
            sr.color = c;
    }

    // Scene-view only, purely for debugging. Shows the ghost colliders' real
    // bounds and the last blocked/valid result.
    private void OnDrawGizmos()
    {
        if (_ghost == null || _testColliders == null) return;

        Gizmos.color = _lastBlocked ? Color.red : Color.green;
        foreach (var col in _testColliders)
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}