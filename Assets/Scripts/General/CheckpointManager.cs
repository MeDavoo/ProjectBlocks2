using UnityEngine;

// Tracks the current respawn point. Starts at the Player's spawn position
// (set by PlayerController on Start) and updates whenever a checkpoint
// block gets placed (set by BuildPlacementController).
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    public Vector3 RespawnPoint { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    public void SetCheckpoint(Vector3 worldPos)
    {
        RespawnPoint = worldPos;
        Debug.Log($"Checkpoint set to {worldPos}");
    }
}