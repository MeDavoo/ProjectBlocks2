using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Displays the current block's icon on the grab button, plus the next
// 3 upcoming blocks in preview slots. Purely visual - doesn't grab anything.
public class BlockQueueUI : MonoBehaviour
{
    [Header("Current (grabbable) icon - usually the grab button's own Image")]
    [SerializeField] private Image currentIcon;

    [Header("Upcoming previews - element 0 = slot 1 (next up) ... element 2 = slot 3")]
    [SerializeField] private Image[] previewIcons;

    private void OnEnable()
    {
        ForcePreserveAspect();

        if (BlockQueueManager.Instance == null) return;

        BlockQueueManager.Instance.OnQueueChanged += HandleQueueChanged;

        // in case the queue was already generated before this UI turned on
        if (BlockQueueManager.Instance.Queue.Count > 0)
            HandleQueueChanged(BlockQueueManager.Instance.Queue);
    }

    private void OnDisable()
    {
        if (BlockQueueManager.Instance != null)
            BlockQueueManager.Instance.OnQueueChanged -= HandleQueueChanged;
    }

    private void HandleQueueChanged(IReadOnlyList<BlockDefinition> queue)
    {
        if (currentIcon != null)
        {
            bool hasCurrent = queue.Count > 0 && queue[0] != null;
            currentIcon.enabled = hasCurrent;
            if (hasCurrent) currentIcon.sprite = queue[0].uiIcon;
        }

        for (int i = 0; i < previewIcons.Length; i++)
        {
            if (previewIcons[i] == null) continue;

            int queueIndex = i + 1; // preview slots start after the current one
            bool has = queueIndex < queue.Count && queue[queueIndex] != null;

            previewIcons[i].enabled = has;
            if (has) previewIcons[i].sprite = queue[queueIndex].uiIcon;
        }
    }

    // guarantees Preserve Aspect is on for every icon regardless of Inspector
    // state - matters here specifically because sprites are only assigned at
    // runtime, so the editor checkbox has nothing to preview against beforehand
    private void ForcePreserveAspect()
    {
        if (currentIcon != null) currentIcon.preserveAspect = true;

        foreach (var img in previewIcons)
            if (img != null) img.preserveAspect = true;
    }
}