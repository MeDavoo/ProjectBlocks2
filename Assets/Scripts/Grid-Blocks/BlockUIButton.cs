using UnityEngine;
public class BlockUIButton : MonoBehaviour
{
    [SerializeField] private BlockDefinition definition;
    [SerializeField] private BuildPlacementController placementController;

    public void OnClick() => placementController.BeginPlacement(definition);
}