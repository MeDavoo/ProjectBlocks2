using System.Collections.Generic;
using UnityEngine;

// How the camera behaves inside a room.
//   Auto   - locked and centered if the room (nearly) fits the view, otherwise follows the player
//   Fixed  - always locked and centered, never moves
//   Follow - always follows the player, confined to the room
public enum RoomCameraMode { Auto, Fixed, Follow }

[ExecuteAlways]
[RequireComponent(typeof(BoxCollider2D))]
public class RoomBounds : MonoBehaviour
{
    [Header("Tile-based placement")]
    [Tooltip("This room's bottom-left corner, in tile coordinates - not world units.")]
    [SerializeField] private Vector2Int positionInTiles = Vector2Int.zero;
    [Tooltip("Room size in tiles - e.g. 20x12 tiles instead of dragging a float.")]
    [SerializeField] private Vector2Int sizeInTiles = new Vector2Int(20, 12);
    [Tooltip("World units per tile - match your environment Tilemap's cell size.")]
    [SerializeField] private float tileSize = 1f;

    [Header("Camera")]
    [Tooltip("Auto = locked shot when the room fits the view, follows the player when it's bigger.\n" +
             "Fixed = always locked and centered.\nFollow = always follows the player.")]
    [SerializeField] private RoomCameraMode cameraMode = RoomCameraMode.Auto;

    [Header("Editor Preview")]
    [Tooltip("Optional - assign a camera rig here to preview this room's framing live in the Inspector, no Play needed.")]
    [SerializeField] private RoomCameraRig previewCameraRig;

    [Header("Debug")]
    [SerializeField] private string roomName = "Room";
    [SerializeField] private Color gizmoColor = new Color(1f, 0.92f, 0.016f, 0.8f); // yellow

    public static readonly List<RoomBounds> All = new();

    private BoxCollider2D _box;
    public BoxCollider2D Box => _box;
    public Bounds WorldBounds => _box.bounds;
    public RoomCameraMode CameraMode => cameraMode;

    private void Awake() { _box = GetComponent<BoxCollider2D>(); ApplyTileTransform(); }
    private void OnValidate() => ApplyTileTransform();

    private void OnEnable()  => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void ApplyTileTransform()
    {
        if (_box == null) _box = GetComponent<BoxCollider2D>();
        if (_box == null) return;

        _box.isTrigger = true;
        _box.size = new Vector2(sizeInTiles.x * tileSize, sizeInTiles.y * tileSize);
        _box.offset = Vector2.zero;

        // bottom-left corner (in tiles) -> world-space center, since the Transform sits at the box's center
        transform.position = new Vector3(
            (positionInTiles.x + sizeInTiles.x / 2f) * tileSize,
            (positionInTiles.y + sizeInTiles.y / 2f) * tileSize,
            transform.position.z);

        if (!Application.isPlaying && previewCameraRig != null)
            previewCameraRig.EnterRoom(this);
    }

    private void OnDrawGizmos()
    {
        var box = _box != null ? _box : GetComponent<BoxCollider2D>();
        if (box == null) return;

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(transform.TransformPoint(box.offset), box.size);

#if UNITY_EDITOR
        UnityEditor.Handles.color = gizmoColor;
        UnityEditor.Handles.Label(
            transform.TransformPoint(box.offset) + Vector3.up * (box.size.y / 2f + 0.3f),
            cameraMode == RoomCameraMode.Auto ? roomName : $"{roomName} ({cameraMode})");
#endif
    }
}
