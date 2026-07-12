using UnityEngine;
using Unity.Cinemachine;

// Smoothly fades the Builder camera's Cinemachine Volume Settings weight
// in/out based on whether a block is currently selected for placement.
// Weight 0 = fully off (falls back to whatever's below, e.g. the Player's
// normal look). Weight 1 = full effect. Every override in the profile
// (Lens Distortion, Chromatic Aberration, etc.) fades together since
// they're all driven by this one weight value.
public class BuildVolumeFader : MonoBehaviour
{
    [Header("Volume")]
    [SerializeField] private CinemachineVolumeSettings volumeSettings;

    [Header("Weight")]
    [Tooltip("Weight while no block is selected. 0 = fully off, matches the normal camera look.")]
    [SerializeField] private float idleWeight = 0f;
    [Tooltip("Weight while a block is selected for placement. 1 = full effect.")]
    [SerializeField] private float selectedWeight = 1f;
    [Tooltip("Higher = faster fade. Weight units per second.")]
    [SerializeField] private float fadeSpeed = 2f;

    private float _currentWeight;
    private float _targetWeight;

    private void OnEnable()
    {
        _currentWeight = idleWeight;
        _targetWeight = idleWeight;
        ApplyWeight(_currentWeight);

        BuildPlacementController.OnSelectionChanged += HandleSelectionChanged;
    }

    private void OnDisable()
    {
        BuildPlacementController.OnSelectionChanged -= HandleSelectionChanged;
    }

    private void HandleSelectionChanged(bool selected)
    {
        _targetWeight = selected ? selectedWeight : idleWeight;
    }

    private void Update()
    {
        if (Mathf.Approximately(_currentWeight, _targetWeight)) return;

        _currentWeight = Mathf.MoveTowards(_currentWeight, _targetWeight, fadeSpeed * Time.deltaTime);
        ApplyWeight(_currentWeight);
    }

    private void ApplyWeight(float w)
    {
        if (volumeSettings == null) return;
        volumeSettings.Weight = w;
    }
}