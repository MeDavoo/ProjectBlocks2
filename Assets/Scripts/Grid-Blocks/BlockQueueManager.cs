using System.Collections.Generic;
using UnityEngine;

public class BlockQueueManager : MonoBehaviour
{
    public static BlockQueueManager Instance { get; private set; }

    [System.Serializable]
    public class BlockPoolSet
    {
        public string setName;
        public List<BlockDefinition> blocks;
        [Tooltip("If true, this set is part of the mix from the start. Leave false for sets unlocked later via UnlockPool().")]
        public bool unlockedByDefault = false;
    }

    [Header("Pool Sets")]
    [Tooltip("Define groups of blocks here. Level 1 might only have 'Starter' unlocked; " +
             "later, call UnlockPool(\"Set2\") (e.g. from an item pickup) to fold more blocks into the mix.")]
    [SerializeField] private List<BlockPoolSet> poolSets;

    [Header("Queue")]
    [Tooltip("How many upcoming blocks to preview (not counting the current grabbable one).")]
    [SerializeField] private int previewCount = 3;

    [Header("Checkpoint Block")]
    [Tooltip("Optional. If set, this block is guaranteed to appear once every 'checkpointInterval' blocks.")]
    [SerializeField] private BlockDefinition checkpointBlock;
    [Tooltip("A checkpoint block is forced after this many normal random blocks.")]
    [SerializeField] private int checkpointInterval = 5;

    // index 0 = current (grabbable), index 1..previewCount = upcoming preview, nearest first
    private readonly List<BlockDefinition> _queue = new();

    // blocks currently eligible to be randomly picked - the union of all unlocked pool sets
    private readonly List<BlockDefinition> _activeBlocks = new();

    private int _blocksSinceCheckpoint = 0;

    public System.Action<IReadOnlyList<BlockDefinition>> OnQueueChanged;

    public BlockDefinition Current => _queue.Count > 0 ? _queue[0] : null;
    public IReadOnlyList<BlockDefinition> Queue => _queue;

    private void Awake()
    {
        Instance = this;
        RebuildActiveBlocks();
    }

    private void Start()
    {
        _queue.Clear();
        for (int i = 0; i < previewCount + 1; i++)
            _queue.Add(GetNextBlock());

        RaiseChanged();
    }

    // called by BuildPlacementController once a block is successfully placed
    public void ConsumeCurrent()
    {
        if (_queue.Count == 0) return;

        _queue.RemoveAt(0);

        // normally this adds one new block. After a sold block was put back the queue is one longer
        // than usual, so it simply shrinks back - no new random block, which means no re-rolling
        while (_queue.Count < previewCount + 1)
            _queue.Add(GetNextBlock());

        RaiseChanged();
    }

    // puts a sold block back at the FRONT of the queue, so it becomes the current block.
    // Whatever was current before (even if it is in the player's hand) moves back one place.
    public void ReturnBlock(BlockDefinition def)
    {
        if (def == null) return;

        _queue.Insert(0, def);
        RaiseChanged();
    }

    // ── Pool unlocking ──────────────────────────────────────────────────
    public void UnlockPool(string setName)
    {
        var set = poolSets.Find(s => s.setName == setName);
        if (set == null)
        {
            Debug.LogWarning($"BlockQueueManager: no pool set named '{setName}'.");
            return;
        }

        set.unlockedByDefault = true; // reuse the flag as the runtime "is unlocked" state
        RebuildActiveBlocks();
    }

    public void UnlockPool(int index)
    {
        if (index < 0 || index >= poolSets.Count)
        {
            Debug.LogWarning($"BlockQueueManager: pool index {index} out of range.");
            return;
        }

        poolSets[index].unlockedByDefault = true;
        RebuildActiveBlocks();
    }

    private void RebuildActiveBlocks()
    {
        _activeBlocks.Clear();
        foreach (var set in poolSets)
        {
            if (!set.unlockedByDefault || set.blocks == null) continue;
            _activeBlocks.AddRange(set.blocks);
        }
    }

    // ── Block generation ────────────────────────────────────────────────
    private BlockDefinition GetNextBlock()
    {
        if (checkpointBlock != null &&
            checkpointInterval > 0 &&
            _blocksSinceCheckpoint >= checkpointInterval)
        {
            _blocksSinceCheckpoint = 0;
            return checkpointBlock;
        }

        _blocksSinceCheckpoint++;
        return PickRandom();
    }

    private BlockDefinition PickRandom()
    {
        if (_activeBlocks.Count == 0)
        {
            Debug.LogWarning("BlockQueueManager: no unlocked pool sets have any blocks.");
            return null;
        }

        if (_activeBlocks.Count == 1) return _activeBlocks[0]; // no other choice possible

        BlockDefinition lastInQueue = _queue.Count > 0 ? _queue[_queue.Count - 1] : null;

        BlockDefinition pick;
        do
        {
            pick = _activeBlocks[Random.Range(0, _activeBlocks.Count)];
        }
        while (pick == lastInQueue);

        return pick;
    }

    private void RaiseChanged() => OnQueueChanged?.Invoke(_queue);
}