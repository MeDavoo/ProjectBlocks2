using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class BuildPlacementController : MonoBehaviour
{
    // fires whenever a block becomes selected for placement (true) or placement ends (false) -
    // build zones can subscribe to this to brighten their grid overlay without a direct reference
    public static event System.Action<bool> OnSelectionChanged;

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

    private BlockDefinition _selected;
    private GameObject _ghost;
    private SpriteRenderer[] _ghostRenderers;
    private Collider2D[] _ghostColliders;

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

        BeginPlacement(current);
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

        bool blocked = CheckGhostOverlap();
        bool valid = !blocked;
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

    // tests the ghost's ACTUAL collider shapes against obstacleMask - handles
    // L-shapes, holes, anything, since it's real polygon-vs-polygon detection,
    // not a bounding box
    private bool CheckGhostOverlap()
    {
        if (_ghostColliders == null || _ghostColliders.Length == 0) return false;

        _filter.SetLayerMask(obstacleMask);
        _filter.useTriggers = true;

        foreach (var col in _ghostColliders)
        {
            _overlapResults.Clear();
            int count = Physics2D.OverlapCollider(col, _filter, _overlapResults);
            if (count > 0) return true;
        }

        return false;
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
        if (_ghost == null || _ghostColliders == null) return;

        Gizmos.color = _lastBlocked ? Color.red : Color.green;
        foreach (var col in _ghostColliders)
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}