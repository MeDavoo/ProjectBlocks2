using UnityEngine;

// Smoothly fades the grid overlay's opacity based on whether a block is
// currently selected for placement. Assign the SpriteRenderer this overlay
// uses to draw itself.
public class GridOverlayFader : MonoBehaviour
{
    [Header("Opacity")]
    [SerializeField] private float idleAlpha = 0.15f;
    [SerializeField] private float selectedAlpha = 0.6f;
    [Tooltip("Higher = faster fade. Alpha units per second.")]
    [SerializeField] private float fadeSpeed = 4f;

    [Header("Target")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private float _currentAlpha;
    private float _targetAlpha;

    private void OnEnable()
    {
        _currentAlpha = idleAlpha;
        _targetAlpha = idleAlpha;
        ApplyAlpha(_currentAlpha);

        BuildPlacementController.OnSelectionChanged += HandleSelectionChanged;
    }

    private void OnDisable()
    {
        BuildPlacementController.OnSelectionChanged -= HandleSelectionChanged;
    }

    private void HandleSelectionChanged(bool selected)
    {
        _targetAlpha = selected ? selectedAlpha : idleAlpha;
    }

    private void Update()
    {
        if (Mathf.Approximately(_currentAlpha, _targetAlpha)) return;

        _currentAlpha = Mathf.MoveTowards(_currentAlpha, _targetAlpha, fadeSpeed * Time.deltaTime);
        ApplyAlpha(_currentAlpha);
    }

    private void ApplyAlpha(float a)
    {
        if (spriteRenderer == null) return;

        var c = spriteRenderer.color;
        c.a = a;
        spriteRenderer.color = c;
    }
}