using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using Unity.Cinemachine;

// Solo testing lets one person flip between Player and Builder with Tab.
// Real co-op doesn't — each person stays in their own role the whole game.
//
// IsMultiplayer is exposed as a static so ANY script can check it without
// needing a direct reference to this GameManager
public class GameManager : MonoBehaviour
{
    public enum Focus { Player, Builder }

    [Header("Mode")]
    [Tooltip("OFF = solo testing, Tab swaps focus between Player and Builder.\nON = real co-op, each player stays in their own role, Tab does nothing.")]
    [SerializeField] private bool isMultiplayer = false;

    // Mirrors isMultiplayer so other scripts can check it without a reference to this object.
    public static bool IsMultiplayer { get; private set; }

    public static GameManager Instance { get; private set; }

    // true when the Builder's controls should be live: always in co-op, only while focused in solo
    public static bool BuilderCanBuild =>
        IsMultiplayer || (Instance != null && Instance.CurrentFocus == Focus.Builder);

    [Header("Cameras")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private CinemachineCamera builderCamera;

    [Header("Controllers")]
    [SerializeField] private PlayerController playerController;   // the Player's movement
    [SerializeField] private BuilderController builderController; // the Builder's hand/mouse control

    [Header("Building")]
    [Tooltip("Solo-mode only: cancels any in-progress block selection when Tab-swapping focus, " +
             "same as right-clicking to cancel. Prevents leaving a ghost block active on the wrong screen.")]
    [SerializeField] private BuildPlacementController buildPlacementController;

    [Header("UI (swaps based on focus)")]
    [SerializeField] private GameObject playerGUI;
    [SerializeField] private GameObject builderGUI;

    [Header("Input (solo only)")]
    [SerializeField] private InputAction toggleAction;

    [Header("World Objects")]
    [SerializeField] private GameObject builderGridOverlay;
    public Focus CurrentFocus { get; private set; } = Focus.Player;

    private void Awake()
    {
        Instance = this;
        IsMultiplayer = isMultiplayer;
    }

    private void OnEnable()
    {
        toggleAction.Enable();
        toggleAction.performed += OnTogglePressed;
    }

    private void OnDisable()
    {
        toggleAction.performed -= OnTogglePressed;
        toggleAction.Disable();
    }

    private void Start()
    {
        ApplyFocus();
    }

    private void OnTogglePressed(InputAction.CallbackContext ctx)
    {
        if (isMultiplayer) return; // real co-op: roles are fixed, ignore Tab entirely

        CancelActiveBlockSelection();

        CurrentFocus = CurrentFocus == Focus.Player ? Focus.Builder : Focus.Player;
        Debug.Log($"Current Focus = {CurrentFocus}");
        ApplyFocus();
    }

    public void SetFocus(Focus focus)
    {
        if (isMultiplayer) return;

        CancelActiveBlockSelection();

        CurrentFocus = focus;
        ApplyFocus();
    }

    // Solo-only: unselects any block currently being placed, same as right-click,
    // so switching to the Player mid-placement doesn't leave a ghost hanging around
    // or cause weird input state on the wrong screen.
    private void CancelActiveBlockSelection()
    {
        if (isMultiplayer) return;
        if (buildPlacementController != null)
            buildPlacementController.CancelSelection();
    }

    private void ApplyFocus()
    {
        bool builderFocused = CurrentFocus == Focus.Builder;

        playerCamera.Priority = builderFocused ? 0 : 100;
        builderCamera.Priority = builderFocused ? 100 : 0;

        playerController.SetMovementLocked(builderFocused);
        builderController.SetInputEnabled(builderFocused);

        playerGUI.SetActive(!builderFocused);
        builderGUI.SetActive(builderFocused);

        builderGridOverlay.SetActive(builderFocused);
    }
}