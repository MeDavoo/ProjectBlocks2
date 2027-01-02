using UnityEngine;
using System;

[RequireComponent(typeof(Collider2D))]
public class SoulOrb : MonoBehaviour
{
    [Tooltip("Bubbles this soul gives the Builder.")]
    [SerializeField] private int bubblesGiven = 1;
    [SerializeField] private GameObject pickupVfx;

    [Header("Spin")]
    [Tooltip("Degrees per second. Positive = counter-clockwise, negative = clockwise, 0 = no spin.")]
    [SerializeField] private float spinSpeed = 180f;
    [Tooltip("What spins. Leave empty to spin this whole object. Assign just the art child if you want the collider to stay still.")]
    [SerializeField] private Transform spinTarget;
 
    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }
 
    private bool _collected; // Destroy() only happens at the end of the frame, so guard against a second trigger in the same frame

    private void Awake()
    {
        if (spinTarget == null) spinTarget = transform;
    }

    private void Update()
    {
        if (spinSpeed != 0f)
            spinTarget.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected) return;

        // Only the Runner should be able to pick these up.
        bool isPlayer = other.GetComponentInParent<PlayerController>() != null;
        if (!isPlayer) return;
 
        if (BuilderPowerController.Instance == null)
        {
            Debug.LogWarning("SoulOrb collected, but no BuilderPowerController found in the scene.");
            return;
        }
 
        _collected = true;
        BuilderPowerController.Instance.AddBubbles(bubblesGiven);
 
        if (pickupVfx != null)
            Instantiate(pickupVfx, transform.position, Quaternion.identity);
 
        // Swap to pooling later if orbs spawn/despawn a lot.
        Destroy(gameObject);
    }
}
