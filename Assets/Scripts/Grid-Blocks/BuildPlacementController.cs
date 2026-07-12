using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class BuildPlacementController : MonoBehaviour
{
    public static event System.Action<bool> OnSelectionChanged;

    [SerializeField] private Camera builderCamera;
    [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

    [Tooltip("Layers considered solid for placement.")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("Layer used by the placement ghost.")]
    [SerializeField] private string ghostLayerName = "GhostPreview";

    private BlockDefinition _selected;
    private GameObject _ghost;

    private SpriteRenderer[] _ghostRenderers;
    private Collider2D _placementCollider;

    private ContactFilter2D _filter;
    private readonly List<Collider2D> _overlapResults = new();

    private bool _lastBlocked;

    public void BeginPlacement(BlockDefinition def)
    {
        CancelPlacement();

        _selected = def;
        _ghost = Instantiate(def.worldPrefab);

        PrepGhostVisual(_ghost);

        OnSelectionChanged?.Invoke(true);
    }

    public void GrabCurrentBlockFromQueue()
    {
        var current = BlockQueueManager.Instance.Current;
        if (current == null)
            return;

        BeginPlacement(current);
    }

    private void Update()
    {
        if (_selected == null || _ghost == null)
            return;

        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        mouseScreen.z = Mathf.Abs(builderCamera.transform.position.z);

        Vector3 mouseWorld = builderCamera.ScreenToWorldPoint(mouseScreen);

        Vector3Int cell = GridManager.Instance.WorldToCell(mouseWorld);
        Vector2 targetPos = GridManager.Instance.CellToWorld(cell);

        _ghost.transform.position = targetPos;

        bool blocked = CheckGhostOverlap();
        bool valid = !blocked;

        _lastBlocked = blocked;

        TintGhost(valid ? validColor : invalidColor);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (valid)
                TryPlace(targetPos);
            else
                Debug.Log("Can't place here — something's in the way");
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
            CancelPlacement();
    }

    private bool CheckGhostOverlap()
    {
        if (_placementCollider == null)
            return false;

        _filter.SetLayerMask(obstacleMask);
        _filter.useTriggers = true;

        _overlapResults.Clear();

        return Physics2D.OverlapCollider(
            _placementCollider,
            _filter,
            _overlapResults) > 0;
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

        BlockQueueManager.Instance.ConsumeCurrent();

        CancelPlacement();
    }

    public void CancelSelection()
    {
        CancelPlacement();
    }

    private void CancelPlacement()
    {
        bool wasSelecting = _ghost != null;

        if (_ghost != null)
            Destroy(_ghost);

        _ghost = null;
        _selected = null;
        _ghostRenderers = null;
        _placementCollider = null;

        if (wasSelecting)
            OnSelectionChanged?.Invoke(false);
    }

    private void PrepGhostVisual(GameObject ghost)
    {
        _ghostRenderers = ghost.GetComponentsInChildren<SpriteRenderer>();

        int ghostLayer = LayerMask.NameToLayer(ghostLayerName);

        if (ghostLayer == -1)
        {
            Debug.LogWarning($"Layer '{ghostLayerName}' doesn't exist.");
        }

        // Disable every collider on the ghost.
        foreach (var col in ghost.GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        // Find the dedicated placement collider.
        PlacementCollider placement =
            ghost.GetComponentInChildren<PlacementCollider>();

        if (placement == null)
        {
            Debug.LogError($"{ghost.name} has no PlacementCollider child.");
            return;
        }

        _placementCollider = placement.GetComponent<Collider2D>();

        if (_placementCollider == null)
        {
            Debug.LogError("PlacementCollider has no Collider2D.");
            return;
        }

        _placementCollider.enabled = true;
        _placementCollider.isTrigger = true;

        if (ghostLayer != -1)
            _placementCollider.gameObject.layer = ghostLayer;
    }

    private void TintGhost(Color c)
    {
        if (_ghostRenderers == null)
            return;

        foreach (var sr in _ghostRenderers)
            sr.color = c;
    }

    private void OnDrawGizmos()
    {
        if (_placementCollider == null)
            return;

        Gizmos.color = _lastBlocked ? Color.red : Color.green;

        Gizmos.DrawWireCube(
            _placementCollider.bounds.center,
            _placementCollider.bounds.size);
    }
}