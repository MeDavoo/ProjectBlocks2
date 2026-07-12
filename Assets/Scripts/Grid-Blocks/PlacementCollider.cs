using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlacementCollider : MonoBehaviour
{
    public Collider2D Collider { get; private set; }

    private void Awake()
    {
        Collider = GetComponent<Collider2D>();
    }
}