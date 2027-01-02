using System;
using UnityEngine;

// The Builder's block budget, counted in bubbles. One block = one bubble.
// Souls the Runner collects give bubbles back, up to the max.
public class BuilderPowerController : MonoBehaviour
{
    public static BuilderPowerController Instance { get; private set; }

    [Header("Bubbles")]
    [SerializeField] private int maxBubbles = 5;
    [SerializeField] private int startingBubbles = 3;

    public int MaxBubbles => maxBubbles;
    public int Bubbles { get; private set; }
    public bool HasBubble => Bubbles > 0;

    // (current, max)
    public event Action<int, int> OnBubblesChanged;

    private void Awake()
    {
        Instance = this;
        Bubbles = Mathf.Clamp(startingBubbles, 0, maxBubbles);
    }

    public void AddBubbles(int amount)
    {
        if (amount <= 0) return;
        int before = Bubbles;
        Bubbles = Mathf.Min(Bubbles + amount, maxBubbles);
        if (Bubbles != before) OnBubblesChanged?.Invoke(Bubbles, maxBubbles);
    }

    public bool TrySpendBubble()
    {
        if (Bubbles <= 0) return false;
        Bubbles--;
        OnBubblesChanged?.Invoke(Bubbles, maxBubbles);
        return true;
    }

    // for upgrades / chapters that raise the cap
    public void SetMax(int newMax)
    {
        maxBubbles = Mathf.Max(0, newMax);
        Bubbles = Mathf.Min(Bubbles, maxBubbles);
        OnBubblesChanged?.Invoke(Bubbles, maxBubbles);
    }
}
