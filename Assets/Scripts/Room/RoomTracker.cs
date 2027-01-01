using UnityEngine;

public class RoomTracker : MonoBehaviour
{
    [SerializeField] private RoomCameraRig cameraRig;
    private RoomBounds _currentRoom;

    private void LateUpdate()
    {
        Vector2 pos = transform.position;

        if (_currentRoom != null && Contains2D(_currentRoom.WorldBounds, pos))
            return;

        RoomBounds found = null;
        foreach (var room in RoomBounds.All)
        {
            if (Contains2D(room.WorldBounds, pos)) { found = room; break; }
        }

        if (found == _currentRoom) return; // no change (still in the gap, or same room)

        if (found == null)
            RoomTransitionManager.Instance?.BeginFadeOut();          // left a room into the gap
        else if (_currentRoom == null)
            RoomTransitionManager.Instance?.FinishFadeIn(cameraRig, found); // arrived from the gap
        else
            RoomTransitionManager.Instance?.TransitionTo(cameraRig, found); // rooms touch directly, no gap

        _currentRoom = found;
    }

    private static bool Contains2D(Bounds b, Vector2 p) =>
        p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
}