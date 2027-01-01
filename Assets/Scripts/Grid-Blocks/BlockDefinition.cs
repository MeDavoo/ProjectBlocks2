using UnityEngine;

[CreateAssetMenu(menuName = "Blocks/Block Definition")]
public class BlockDefinition : ScriptableObject
{
    public string blockName;
    public Sprite uiIcon;      // shown in the build UI
    public GameObject worldPrefab; // what actually gets placed
    public float powerCost = 10f;

    [Tooltip("Cells this block occupies, relative to its origin cell (0,0). " +
             "A 4x4 cube = every (x,y) from 0..3. A 1x1 = just (0,0).")]
    public Vector2Int[] footprint = { Vector2Int.zero };

    [Tooltip("If true, placing this block also moves the respawn checkpoint to its location.")]
    public bool isCheckpointBlock = false;

    public Vector2Int Size
    {
        get
        {
            int maxX = 0, maxY = 0;
            foreach (var c in footprint) { maxX = Mathf.Max(maxX, c.x); maxY = Mathf.Max(maxY, c.y); }
            return new Vector2Int(maxX + 1, maxY + 1);
        }
    }
}