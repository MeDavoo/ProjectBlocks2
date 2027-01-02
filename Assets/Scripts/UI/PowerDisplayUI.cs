using UnityEngine;
using UnityEngine.UI;

// Shows the Builder's bubbles. Put your own bubble Images in the scene wherever you
// like and drag them into "Bubbles" in order (first = first to fill, last = first to pop).
// Bubbles beyond the current max are hidden.
public class PowerDisplayUI : MonoBehaviour
{
    [SerializeField] private BuilderPowerController power;

    [Header("Bubbles (in order)")]
    [SerializeField] private Image[] bubbles;

    [Header("Look")]
    [SerializeField] private Sprite fullSprite;
    [Tooltip("Optional. Leave empty to just dim the bubble when it is used.")]
    [SerializeField] private Sprite emptySprite;
    [SerializeField, Range(0f, 1f)] private float emptyAlpha = 0.25f;

    [Header("Fill effect")]
    [Tooltip("One copy of this is created for each bubble and kept. It is switched ON while the bubble is full and OFF while it is empty. " +
             "Drag your particle prefab here. Use a LOOPING effect.")]
    [SerializeField] private GameObject fillVfx;
    [Tooltip("How far BEHIND the bubble image the effect sits (local Z). Bigger = further back.")]
    [SerializeField] private float vfxLocalZ = 3.5f;
    [Tooltip("Draw order for particle renderers inside the effect. Keep it BELOW the Canvas's Sort Order (100) so it draws behind the bubble, " +
             "and above your game sprites (about 50) so it isn't hidden by the level.")]
    [SerializeField] private int vfxSortingOrder = 99;
    [Tooltip("Nudge the effect from the bubble's centre, in world units.")]
    [SerializeField] private Vector3 vfxOffset = Vector3.zero;

    private GameObject[] _vfx; // one per bubble, created once

    private void OnEnable()
    {
        if (power == null) power = BuilderPowerController.Instance;
        if (power == null) return;

        power.OnBubblesChanged += Refresh;
        Refresh(power.Bubbles, power.MaxBubbles);
    }

    private void OnDisable()
    {
        if (power != null) power.OnBubblesChanged -= Refresh;
    }

    private void Refresh(int current, int max)
    {
        EnsureVfx();

        for (int i = 0; i < bubbles.Length; i++)
        {
            var img = bubbles[i];
            if (img == null) continue;

            img.gameObject.SetActive(i < max);

            bool full = i < current;
            if (full && fullSprite != null) img.sprite = fullSprite;
            else if (!full && emptySprite != null) img.sprite = emptySprite;

            var c = img.color;
            c.a = (full || emptySprite != null) ? 1f : emptyAlpha;
            img.color = c;

            // effect is on only while this bubble is full (and the bubble itself is shown)
            if (_vfx != null && _vfx[i] != null)
                _vfx[i].SetActive(full && i < max);
        }
    }

    // makes exactly one effect per bubble, the first time it is needed
    private void EnsureVfx()
    {
        if (_vfx != null || fillVfx == null) return;

        _vfx = new GameObject[bubbles.Length];
        for (int i = 0; i < bubbles.Length; i++)
        {
            if (bubbles[i] == null) continue;
            _vfx[i] = CreateVfx(bubbles[i]);
            _vfx[i].SetActive(false);
        }
    }

    private GameObject CreateVfx(Image bubble)
    {
        // next to the bubble (same parent) and just BEFORE it in the hierarchy,
        // so UI elements in the effect draw behind the bubble image
        Transform parent = bubble.transform.parent;
        var go = Instantiate(fillVfx, parent);
        go.transform.position = bubble.transform.position + vfxOffset;
        go.transform.SetSiblingIndex(bubble.transform.GetSiblingIndex());

        // push it back in Z so it sits behind the image
        Vector3 lp = go.transform.localPosition;
        lp.z = bubble.transform.localPosition.z + vfxLocalZ;
        go.transform.localPosition = lp;

        // particle / sprite renderers ignore the hierarchy order, they use a sorting order
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.sortingLayerID = bubble.canvas != null ? bubble.canvas.sortingLayerID : 0;
            r.sortingOrder = vfxSortingOrder;
        }

        return go;
    }
}
