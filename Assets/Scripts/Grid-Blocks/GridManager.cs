using UnityEngine;
using UnityEngine.Tilemaps;

// Now only responsible for grid math (snapping mouse position to cells).
// Occupancy/overlap is handled by physics in BuildPlacementController instead
// of a hand-tracked dictionary - more reliable for arbitrary block shapes.
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Tooltip("The environment tilemap - used only for grid cell size/snapping.")]
    [SerializeField] private Tilemap environmentTilemap;

    public Vector2 CellSize => environmentTilemap.cellSize;

    private void Awake() => Instance = this;

    public Vector3Int WorldToCell(Vector2 worldPos) => environmentTilemap.WorldToCell(worldPos);

    public Vector2 CellToWorld(Vector3Int cell) => environmentTilemap.CellToWorld(cell);
}