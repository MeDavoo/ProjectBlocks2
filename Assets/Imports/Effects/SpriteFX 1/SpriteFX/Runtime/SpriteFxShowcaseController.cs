using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpriteFX
{
    public class SpriteFxShowcaseController : MonoBehaviour
    {
        public enum ViewMode
        {
            Focus,
            AllGrid
        }

        [Header("Catalog")]
        [SerializeField] private SpriteFxAsset[] effects = Array.Empty<SpriteFxAsset>();
        [SerializeField] private Sprite[] listThumbnails = Array.Empty<Sprite>();

        [Header("Scene References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PixelPerfectCamera pixelPerfectCamera;
        [SerializeField] private Transform stageRoot;
        [SerializeField] private SpriteRenderer anchorCrosshair;
        [SerializeField] private Material unlitMaterial;
        [SerializeField] private Material additiveMaterial;
        [SerializeField] private Material emissiveMaterial;
        [SerializeField] private Volume globalVolume;

        [Header("Pixel UI Sprites")]
        [SerializeField] private Sprite buttonNormalSprite;
        [SerializeField] private Sprite buttonActiveSprite;

        [Header("UI References")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private UnityEngine.UI.Button listItemTemplate;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;
        [SerializeField] private TMPro.TextMeshProUGUI detailsText;
        [SerializeField] private TMPro.TextMeshProUGUI statusText;
        [SerializeField] private TMPro.TextMeshProUGUI eventToastText;
        [SerializeField] private UnityEngine.UI.Button prevButton;
        [SerializeField] private UnityEngine.UI.Button replayButton;
        [SerializeField] private UnityEngine.UI.Button nextButton;
        [SerializeField] private UnityEngine.UI.Button triggerEndButton;
        [SerializeField] private UnityEngine.UI.Button modeButton;
        [SerializeField] private TMPro.TextMeshProUGUI modeButtonLabel;
        [SerializeField] private UnityEngine.UI.Button bgButton;
        [SerializeField] private TMPro.TextMeshProUGUI bgButtonLabel;
        [SerializeField] private UnityEngine.UI.Button scaleButton;
        [SerializeField] private TMPro.TextMeshProUGUI scaleButtonLabel;
        [SerializeField] private UnityEngine.UI.Button overlayButton;
        [SerializeField] private TMPro.TextMeshProUGUI overlayButtonLabel;

        [Header("Responsive Layout")]
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private UnityEngine.UI.CanvasScaler canvasScaler;
        [SerializeField] private RectTransform sidebarRect;
        [SerializeField] private RectTransform infoPanelRect;
        [SerializeField] private RectTransform controlBarRect;
        [SerializeField] private RectTransform buttonsRowRect;
        [SerializeField] private UnityEngine.UI.GridLayoutGroup buttonsGrid;
        [SerializeField] private RectTransform titleRect;
        [SerializeField] private RectTransform detailsRect;
        [SerializeField] private RectTransform statusRect;
        [SerializeField] private RectTransform eventToastRect;
        [SerializeField] private UnityEngine.UI.Button listToggleButton;
        [SerializeField] private TMPro.TextMeshProUGUI listToggleLabel;

        private static readonly Color[] BgColors =
        {
            new Color32(0x1A, 0x12, 0x20, 0xFF), // Dark
            new Color32(0x80, 0x80, 0x80, 0xFF), // Mid
            new Color32(0xD8, 0xD0, 0xBC, 0xFF), // Light
        };
        private static readonly string[] BgLabels = { "Bg: Dark", "Bg: Mid", "Bg: Light" };
        private static readonly int[] FocusScales = { 1, 2, 3 };

        private readonly List<UnityEngine.UI.Button> _listButtons = new List<UnityEngine.UI.Button>();
        private readonly List<SpriteFxPlayer> _gridPlayers = new List<SpriteFxPlayer>();

        private SpriteFxPlayer _focusPlayer;
        private ViewMode _viewMode = ViewMode.Focus;
        private int _selectedIndex;
        private int _bgIndex;
        private int _scaleIndex = 1; // default 2x
        private bool _showEmissive = true;
        private float _shakeTimer;
        private float _shakeStrength;
        private float _toastTimer;
        private Vector3 _baseCamPos;
        private float _gridReplayTimer;
        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;
        private bool _compactMode;
        private bool _sidebarDrawerOpen;
        private int _lastGridColumns = 7;
        private float _safeCenterX01 = 0.58f;
        private float _safeCenterY01 = 0.50f;
        private bool _uiHidden;

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Let the browser's requestAnimationFrame control pacing (prevents Safari/Chrome stutter)
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
#endif
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null) _baseCamPos = targetCamera.transform.position;
            if (pixelPerfectCamera == null && targetCamera != null)
                pixelPerfectCamera = targetCamera.GetComponent<PixelPerfectCamera>();

            WireButtons();
            BuildSidebar();
        }

        private void Start()
        {
            ApplyResponsiveLayout();
            ApplyBackground();
            ApplyBloomState();
            if (effects != null && effects.Length > 0)
            {
                SelectEffect(0);
            }
            UpdateModeLabels();
        }

        private void WireButtons()
        {
            if (prevButton != null) prevButton.onClick.AddListener(PrevEffect);
            if (nextButton != null) nextButton.onClick.AddListener(NextEffect);
            if (replayButton != null) replayButton.onClick.AddListener(ReplayActive);
            if (triggerEndButton != null) triggerEndButton.onClick.AddListener(TriggerEndOnActive);
            if (modeButton != null) modeButton.onClick.AddListener(ToggleViewMode);
            if (bgButton != null) bgButton.onClick.AddListener(CycleBackground);
            if (scaleButton != null) scaleButton.onClick.AddListener(CycleScale);
            if (overlayButton != null) overlayButton.onClick.AddListener(ToggleOverlayMode);
            if (listToggleButton != null) listToggleButton.onClick.AddListener(ToggleSidebarDrawer);
        }

        public void ToggleSidebarDrawer()
        {
            if (!_compactMode) return;
            _sidebarDrawerOpen = !_sidebarDrawerOpen;
            ApplyResponsiveLayout();
        }

        public void ToggleUiHidden()
        {
            SetUiHidden(!_uiHidden);
        }

        public void SetUiHidden(bool hidden)
        {
            _uiHidden = hidden;
            if (canvasRect != null)
                canvasRect.gameObject.SetActive(!hidden);
            SetAnchorMarkersVisible(!hidden && _viewMode == ViewMode.Focus);
            ApplyResponsiveLayout();
        }

        private void BuildSidebar()
        {
            if (listContent == null || listItemTemplate == null || effects == null) return;

            listItemTemplate.gameObject.SetActive(false);
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                var child = listContent.GetChild(i);
                if (child != listItemTemplate.transform)
                    Destroy(child.gameObject);
            }
            _listButtons.Clear();

            for (int i = 0; i < effects.Length; i++)
            {
                int idx = i;
                var fx = effects[i];
                var btn = Instantiate(listItemTemplate, listContent);
                btn.gameObject.SetActive(true);
                btn.name = "Btn_" + (fx != null ? fx.effectName : i.ToString());

                var label = btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (label != null && fx != null)
                {
                    string suffix = fx.HasSections ? " [S]" : (fx.loop ? " [L]" : "");
                    label.text = $"{i + 1:00}. {fx.effectName}{suffix}";
                }

                btn.onClick.AddListener(() =>
                {
                    if (_viewMode == ViewMode.AllGrid)
                        _viewMode = ViewMode.Focus;
                    if (_compactMode && _sidebarDrawerOpen)
                    {
                        _sidebarDrawerOpen = false;
                        ApplyResponsiveLayout();
                    }
                    SelectEffect(idx);
                    UpdateModeLabels();
                });

                _listButtons.Add(btn);
            }
        }

        public void SelectEffect(int index)
        {
            if (effects == null || effects.Length == 0) return;
            _selectedIndex = ((index % effects.Length) + effects.Length) % effects.Length;

            UpdateButtonHighlights();
            if (_viewMode == ViewMode.Focus)
                RebuildFocus();
            else
                RebuildGrid();

            UpdateInfoPanel();
        }

        public void PrevEffect() => SelectEffect(_selectedIndex - 1);
        public void NextEffect() => SelectEffect(_selectedIndex + 1);

        public void ReplayActive()
        {
            if (_viewMode == ViewMode.Focus && _focusPlayer != null)
            {
                _focusPlayer.Play(true);
            }
            else if (_viewMode == ViewMode.AllGrid)
            {
                for (int i = 0; i < _gridPlayers.Count; i++)
                {
                    if (_gridPlayers[i] != null) _gridPlayers[i].Play(true);
                }
            }
        }

        public void TriggerEndOnActive()
        {
            if (_focusPlayer != null)
                _focusPlayer.TriggerEnd(false);
        }

        public void ToggleViewMode()
        {
            _viewMode = _viewMode == ViewMode.Focus ? ViewMode.AllGrid : ViewMode.Focus;
            if (_viewMode == ViewMode.Focus)
                RebuildFocus();
            else
                RebuildGrid();
            UpdateModeLabels();
            UpdateInfoPanel();
        }

        public void CycleBackground()
        {
            _bgIndex = (_bgIndex + 1) % BgColors.Length;
            ApplyBackground();
            UpdateModeLabels();
        }

        public void CycleScale()
        {
            _scaleIndex = (_scaleIndex + 1) % FocusScales.Length;
            if (_viewMode == ViewMode.Focus && _focusPlayer != null)
            {
                float s = FocusScales[_scaleIndex];
                _focusPlayer.transform.localScale = new Vector3(s, s, 1f);
            }
            UpdateModeLabels();
        }

        public void ToggleOverlayMode()
        {
            _showEmissive = !_showEmissive;
            ApplyBloomState();
            if (_focusPlayer != null)
            {
                _focusPlayer.separateAdditiveLayer = _showEmissive;
                _focusPlayer.showEmissiveOverlay = _showEmissive;
                _focusPlayer.SetFrame(_focusPlayer.CurrentFrame);
            }
            for (int i = 0; i < _gridPlayers.Count; i++)
            {
                if (_gridPlayers[i] == null) continue;
                _gridPlayers[i].separateAdditiveLayer = _showEmissive;
                _gridPlayers[i].showEmissiveOverlay = _showEmissive;
                _gridPlayers[i].SetFrame(_gridPlayers[i].CurrentFrame);
            }
            UpdateModeLabels();
        }

        private void ApplyBloomState()
        {
            if (globalVolume != null)
                globalVolume.enabled = _showEmissive;
        }

        private void ClearStage()
        {
            if (stageRoot == null) return;
            for (int i = stageRoot.childCount - 1; i >= 0; i--)
                Destroy(stageRoot.GetChild(i).gameObject);
            _focusPlayer = null;
            _gridPlayers.Clear();
        }

        private SpriteFxPlayer CreatePlayerObject(SpriteFxAsset fx, Transform parent, Vector3 localPos, float scale, bool loopThroughSections)
        {
            var go = new GameObject(fx.effectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
            sr.sortingOrder = 0;

            var player = go.AddComponent<SpriteFxPlayer>();
            player.playOnStart = false;
            player.playOnEnable = false;
            player.onComplete = SpriteFxPlayer.CompletionBehavior.KeepVisible;
            player.separateAdditiveLayer = _showEmissive;
            player.showEmissiveOverlay = _showEmissive;
            player.playSectionsThroughOnce = loopThroughSections;

            SpriteRenderer addSr = null;
            if (fx.hasAddLayer)
            {
                var addGo = new GameObject("AdditiveLayer");
                addGo.transform.SetParent(go.transform, false);
                addSr = addGo.AddComponent<SpriteRenderer>();
                addSr.sharedMaterial = additiveMaterial != null ? additiveMaterial : unlitMaterial;
                addSr.sortingOrder = 1;
            }

            SpriteRenderer emSr = null;
            if (fx.hasEmissiveLayer)
            {
                var emGo = new GameObject("EmissiveLayer");
                emGo.transform.SetParent(go.transform, false);
                emSr = emGo.AddComponent<SpriteRenderer>();
                emSr.sharedMaterial = emissiveMaterial != null
                    ? emissiveMaterial
                    : (additiveMaterial != null ? additiveMaterial : unlitMaterial);
                emSr.sortingOrder = 2;
            }

            player.SetLayerRenderers(addSr, emSr);
            player.SetAsset(fx, true);
            return player;
        }

        private void RebuildFocus()
        {
            ClearStage();
            if (effects == null || effects.Length == 0) return;

            if (pixelPerfectCamera != null)
            {
                pixelPerfectCamera.enabled = true;
                pixelPerfectCamera.cropFrame = PixelPerfectCamera.CropFrame.None;
            }
            UpdateCameraTargets();

            var fx = effects[_selectedIndex];
            float scale = FocusScales[_scaleIndex];
            _focusPlayer = CreatePlayerObject(fx, stageRoot, Vector3.zero, scale, loopThroughSections: false);
            _focusPlayer.OnVfxEvent += HandleFocusEvent;
            _focusPlayer.OnCompleted += () =>
            {
                // Auto-replay one-shots gently after a short beat so the user can watch continuously
                _gridReplayTimer = 0.65f;
            };

            SetAnchorMarkersVisible(true);
        }

        private void RebuildGrid()
        {
            ClearStage();
            if (effects == null || effects.Length == 0) return;

            if (pixelPerfectCamera != null) pixelPerfectCamera.enabled = false;
            int cols = GetGridColumnCount();
            _lastGridColumns = cols;
            UpdateCameraTargets();

            SetAnchorMarkersVisible(false);

            int rows = Mathf.CeilToInt(effects.Length / (float)cols);
            const float cellW = 10.5f;
            const float cellH = 9.2f;
            float startX = -((cols - 1) * cellW) * 0.5f;
            float startY = ((rows - 1) * cellH) * 0.5f;

            for (int i = 0; i < effects.Length; i++)
            {
                var fx = effects[i];
                if (fx == null) continue;
                int c = i % cols;
                int r = i / cols;
                Vector3 cellCenter = new Vector3(startX + c * cellW, startY - r * cellH, 0f);
                float ppu = Mathf.Max(fx.pixelsPerUnit, 1);
                // Center the sprite bounding box inside the grid cell regardless of anchor
                Vector3 pivotToCenter = new Vector3(
                    (fx.frameSize.x * 0.5f - fx.anchorPixels.x) / ppu,
                    (fx.anchorPixels.y - fx.frameSize.y * 0.5f) / ppu,
                    0f);
                var player = CreatePlayerObject(fx, stageRoot, cellCenter - pivotToCenter, 1f, loopThroughSections: true);
                _gridPlayers.Add(player);
            }
            _gridReplayTimer = 1.0f;
        }

        private int GetGridColumnCount()
        {
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 1.777f;
            if (aspect < 0.85f) return 4;
            if (aspect < 1.3f) return 5;
            return 7;
        }

        private void ApplyResponsiveLayout()
        {
            int sw = Mathf.Max(Screen.width, 1);
            int sh = Mathf.Max(Screen.height, 1);
            _lastScreenWidth = sw;
            _lastScreenHeight = sh;
            float screenAspect = sw / (float)sh;

            if (canvasScaler != null)
            {
                canvasScaler.matchWidthOrHeight = screenAspect < 1f ? 0.8f : 0.5f;
                Canvas.ForceUpdateCanvases();
            }

            float canvasW = canvasRect != null && canvasRect.rect.width > 10f ? canvasRect.rect.width : 1920f;
            float canvasH = canvasRect != null && canvasRect.rect.height > 10f ? canvasRect.rect.height : 1080f;

            bool prevCompact = _compactMode;
            _compactMode = screenAspect < 1.15f || canvasW < 1220f;
            if (!_compactMode)
                _sidebarDrawerOpen = false;
            else if (!prevCompact)
                _sidebarDrawerOpen = false;

            float sidebarW = _compactMode
                ? Mathf.Clamp(canvasW * 0.70f, 240f, Mathf.Max(240f, Mathf.Min(330f, canvasW - 192f)))
                : (canvasW < 1680f ? 286f : 322f);

            if (sidebarRect != null)
            {
                bool showSidebar = !_compactMode || _sidebarDrawerOpen;
                sidebarRect.gameObject.SetActive(showSidebar);
                sidebarRect.sizeDelta = new Vector2(sidebarW, 0f);
                if (_compactMode && showSidebar)
                    sidebarRect.SetAsLastSibling();
            }

            if (listToggleButton != null)
            {
                listToggleButton.gameObject.SetActive(_compactMode);
                if (listToggleLabel != null)
                    listToggleLabel.text = _sidebarDrawerOpen ? "Close" : "FX List";
                if (listToggleButton.image != null && buttonNormalSprite != null && buttonActiveSprite != null)
                    listToggleButton.image.sprite = _sidebarDrawerOpen ? buttonActiveSprite : buttonNormalSprite;
            }

            float panelLeft = _compactMode ? 14f : (sidebarW + 14f);
            float panelRight = 14f;
            float panelAvailW = Mathf.Max(220f, canvasW - panelLeft - panelRight);

            float infoHeight = _compactMode ? (panelAvailW < 720f ? 164f : 144f) : 124f;
            if (infoPanelRect != null)
            {
                infoPanelRect.offsetMin = new Vector2(panelLeft, -14f - infoHeight);
                infoPanelRect.offsetMax = new Vector2(-panelRight, -14f);
            }
            if (titleRect != null)
            {
                titleRect.offsetMin = new Vector2(18f, -44f);
                titleRect.offsetMax = new Vector2(_compactMode ? -188f : -58f, -14f);
            }
            if (titleText != null)
                titleText.fontSize = _compactMode ? 20f : 24f;
            if (detailsRect != null)
            {
                detailsRect.offsetMin = new Vector2(18f, 14f - infoHeight);
                detailsRect.offsetMax = new Vector2(-18f, -46f);
            }
            if (detailsText != null)
                detailsText.fontSize = _compactMode ? 13f : 15f;

            float barInnerW = Mathf.Max(180f, panelAvailW - 32f);
            int cols = barInnerW >= 1240f ? 8 : (barInnerW >= 680f ? 4 : 2);
            int rows = 8 / cols;
            float btnH = _compactMode ? 48f : 44f;
            float gapX = barInnerW < 700f ? 6f : 8f;
            const float gapY = 6f;
            float cellW = Mathf.Floor((barInnerW - gapX * (cols - 1)) / cols);
            float gridH = rows * btnH + (rows - 1) * gapY;

            bool stackStatusLines = barInnerW < 780f;
            float headerBlockH = stackStatusLines ? 52f : 42f;
            float barHeight = gridH + headerBlockH + 16f;

            if (controlBarRect != null)
            {
                controlBarRect.offsetMin = new Vector2(panelLeft, 14f);
                controlBarRect.offsetMax = new Vector2(-panelRight, 14f + barHeight);
            }
            if (statusRect != null)
            {
                statusRect.offsetMin = new Vector2(18f, -34f);
                statusRect.offsetMax = new Vector2(stackStatusLines ? -18f : -210f, -12f);
            }
            if (statusText != null)
                statusText.fontSize = stackStatusLines ? 13.5f : 15f;
            if (eventToastRect != null)
            {
                if (stackStatusLines)
                {
                    eventToastRect.offsetMin = new Vector2(18f, -54f);
                    eventToastRect.offsetMax = new Vector2(-18f, -34f);
                }
                else
                {
                    eventToastRect.offsetMin = new Vector2(18f, -36f);
                    eventToastRect.offsetMax = new Vector2(-18f, -12f);
                }
            }
            if (eventToastText != null)
            {
                eventToastText.alignment = stackStatusLines
                    ? TMPro.TextAlignmentOptions.Left
                    : TMPro.TextAlignmentOptions.Right;
                eventToastText.fontSize = stackStatusLines ? 14f : 16f;
            }
            if (buttonsRowRect != null)
            {
                buttonsRowRect.offsetMin = new Vector2(16f, 12f);
                buttonsRowRect.offsetMax = new Vector2(-16f, 12f + gridH);
            }
            if (buttonsGrid != null)
            {
                buttonsGrid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
                buttonsGrid.constraintCount = cols;
                buttonsGrid.spacing = new Vector2(gapX, gapY);
                buttonsGrid.cellSize = new Vector2(cellW, btnH);
            }

            float leftOcc = (_uiHidden || _compactMode) ? 0f : (sidebarW + 14f);
            float topOcc = _uiHidden ? 0f : (14f + infoHeight + 10f);
            float bottomOcc = _uiHidden ? 0f : (14f + barHeight + 10f);
            _safeCenterX01 = _uiHidden ? 0.5f : Mathf.Clamp(((leftOcc + canvasW) * 0.5f) / canvasW, 0.2f, 0.8f);
            _safeCenterY01 = _uiHidden ? 0.5f : Mathf.Clamp(((bottomOcc + (canvasH - topOcc)) * 0.5f) / canvasH, 0.2f, 0.8f);

            UpdateCameraTargets();
            if (_viewMode == ViewMode.AllGrid && GetGridColumnCount() != _lastGridColumns && effects != null && effects.Length > 0)
                RebuildGrid();
        }

        private void UpdateCameraTargets()
        {
            if (targetCamera == null) return;
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 1.777f;

            if (_viewMode == ViewMode.Focus)
            {
                if (pixelPerfectCamera != null)
                {
                    pixelPerfectCamera.cropFrame = PixelPerfectCamera.CropFrame.None;
                    if (aspect < 1f)
                    {
                        pixelPerfectCamera.refResolutionX = 320;
                        pixelPerfectCamera.refResolutionY = 568;
                    }
                    else
                    {
                        pixelPerfectCamera.refResolutionX = 640;
                        pixelPerfectCamera.refResolutionY = 360;
                    }
                }
                if (pixelPerfectCamera == null || !pixelPerfectCamera.enabled)
                    targetCamera.orthographicSize = aspect < 1f ? 15f / Mathf.Max(aspect, 0.4f) : 11.25f;
            }
            else
            {
                int cols = _lastGridColumns > 0 ? _lastGridColumns : GetGridColumnCount();
                int count = effects != null ? effects.Length : 34;
                int rows = Mathf.CeilToInt(count / (float)cols);
                float worldW = cols * 10.5f + 5f;
                float worldH = rows * 9.2f + 5f;
                float safeVertFrac = _uiHidden ? 0.90f : (_compactMode ? 0.55f : 0.72f);
                float safeHorizFrac = _uiHidden ? 0.94f : (_compactMode ? 0.92f : 0.78f);
                float fitH = (worldH * 0.5f) / safeVertFrac;
                float fitW = (worldW * 0.5f) / (Mathf.Max(aspect, 0.35f) * safeHorizFrac);
                targetCamera.orthographicSize = Mathf.Max(22f, fitH, fitW);
            }
            SyncBaseCameraPosition();
        }

        private void SyncBaseCameraPosition()
        {
            if (targetCamera == null) return;
            float halfH = targetCamera.orthographicSize;
            float halfW = halfH * Mathf.Max(targetCamera.aspect, 0.2f);
            float dx01 = _safeCenterX01 - 0.5f;
            float dy01 = _safeCenterY01 - 0.5f;
            _baseCamPos = new Vector3(-dx01 * 2f * halfW, -dy01 * 2f * halfH, -10f);
        }

        private void SetAnchorMarkersVisible(bool visible)
        {
            if (anchorCrosshair != null)
                anchorCrosshair.gameObject.SetActive(visible && !_uiHidden);
        }

        private void HandleFocusEvent(string ev)
        {
            if (eventToastText != null)
            {
                eventToastText.text = $"EVENT: {ev}";
                _toastTimer = 1.2f;
            }
            if (ev.StartsWith("shake:", StringComparison.OrdinalIgnoreCase)
                && float.TryParse(ev.Substring(6), out float px))
            {
                _shakeStrength = px / 16f;
                _shakeTimer = 0.22f;
            }
        }

        private void Update()
        {
            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
                ApplyResponsiveLayout();

            HandleKeyboard();

            if (_viewMode == ViewMode.Focus)
            {
                if (_focusPlayer != null && _focusPlayer.State == SpriteFxPlayer.PlaybackState.Completed)
                {
                    _gridReplayTimer -= Time.deltaTime;
                    if (_gridReplayTimer <= 0f)
                        _focusPlayer.Play(true);
                }
            }
            else
            {
                bool anyFinished = false;
                for (int i = 0; i < _gridPlayers.Count; i++)
                {
                    var p = _gridPlayers[i];
                    if (p != null && p.State == SpriteFxPlayer.PlaybackState.Completed)
                        anyFinished = true;
                }
                if (anyFinished)
                {
                    _gridReplayTimer -= Time.deltaTime;
                    if (_gridReplayTimer <= 0f)
                    {
                        _gridReplayTimer = 0.8f;
                        for (int i = 0; i < _gridPlayers.Count; i++)
                        {
                            var p = _gridPlayers[i];
                            if (p != null && p.State == SpriteFxPlayer.PlaybackState.Completed)
                                p.Play(true);
                        }
                    }
                }
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && eventToastText != null)
                    eventToastText.text = "";
            }

            UpdateLiveStatus();
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;
            SyncBaseCameraPosition();
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float amp = _shakeStrength * Mathf.Clamp01(_shakeTimer / 0.22f);
                Vector2 off = UnityEngine.Random.insideUnitCircle * amp;
                targetCamera.transform.position = _baseCamPos + new Vector3(off.x, off.y, 0f);
            }
            else
            {
                targetCamera.transform.position = _baseCamPos;
            }
        }

        private void HandleKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) PrevEffect();
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) NextEffect();
            if (kb.spaceKey.wasPressedThisFrame) ReplayActive();
            if (kb.eKey.wasPressedThisFrame) TriggerEndOnActive();
            if (kb.gKey.wasPressedThisFrame) ToggleViewMode();
            if (kb.bKey.wasPressedThisFrame) CycleBackground();
            if (kb.lKey.wasPressedThisFrame) ToggleOverlayMode();
            if (kb.hKey.wasPressedThisFrame) ToggleUiHidden();
#endif
        }

        private void ApplyBackground()
        {
            if (targetCamera != null)
                targetCamera.backgroundColor = BgColors[_bgIndex];
            if (anchorCrosshair != null)
            {
                anchorCrosshair.color = _bgIndex == 2
                    ? new Color(0.10f, 0.07f, 0.13f, 0.40f)
                    : new Color(1f, 1f, 1f, 0.32f);
            }
        }

        private void UpdateButtonHighlights()
        {
            for (int i = 0; i < _listButtons.Count; i++)
            {
                var img = _listButtons[i].GetComponent<UnityEngine.UI.Image>();
                if (img == null) continue;
                bool active = i == _selectedIndex;
                if (buttonNormalSprite != null && buttonActiveSprite != null)
                {
                    img.sprite = active ? buttonActiveSprite : buttonNormalSprite;
                    img.color = Color.white;
                }
                else
                {
                    img.color = active
                        ? new Color(0.97f, 0.46f, 0.13f, 0.85f)
                        : new Color(0.16f, 0.18f, 0.25f, 0.85f);
                }
            }
        }

        private void UpdateModeLabels()
        {
            if (modeButtonLabel != null)
                modeButtonLabel.text = _viewMode == ViewMode.Focus ? "Focus (G)" : "Grid 34 (G)";
            if (bgButtonLabel != null)
                bgButtonLabel.text = BgLabels[_bgIndex];
            if (scaleButtonLabel != null)
                scaleButtonLabel.text = $"Scale {FocusScales[_scaleIndex]}x";
            if (overlayButtonLabel != null)
                overlayButtonLabel.text = _showEmissive ? "Bloom: ON" : "Bloom: OFF";

            if (buttonNormalSprite != null && buttonActiveSprite != null)
            {
                if (modeButton != null && modeButton.image != null)
                    modeButton.image.sprite = _viewMode == ViewMode.AllGrid ? buttonActiveSprite : buttonNormalSprite;
                if (overlayButton != null && overlayButton.image != null)
                    overlayButton.image.sprite = _showEmissive ? buttonActiveSprite : buttonNormalSprite;
            }
        }

        private void UpdateInfoPanel()
        {
            if (effects == null || effects.Length == 0) return;
            var fx = effects[_selectedIndex];
            if (fx == null) return;

            if (titleText != null)
                titleText.text = $"{fx.effectName}  [{fx.effectType}]";

            if (detailsText != null)
            {
                string mode = fx.HasSections ? "start / loop / end" : (fx.loop ? "loop" : "one-shot");
                string extras = (fx.hasAddLayer ? "+Add " : "") + (fx.hasEmissiveLayer ? "+Emissive" : "");
                detailsText.text =
                    $"Canvas: {fx.frameSize.x}x{fx.frameSize.y} px  |  Anchor: ({fx.anchorPixels.x}, {fx.anchorPixels.y})  |  {fx.FrameCount} frames ({fx.TotalDurationMs} ms @ {fx.fps} fps)\n" +
                    $"Playback: {mode}  |  Group: {fx.groupName}  {extras}\n" +
                    $"Layers: {fx.layerSummary}";
            }

            if (triggerEndButton != null)
            {
                bool canEnd = _viewMode == ViewMode.Focus && fx.HasSections;
                triggerEndButton.interactable = canEnd;
                if (triggerEndButton.image != null)
                    triggerEndButton.image.color = canEnd ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private void UpdateLiveStatus()
        {
            if (statusText == null) return;
            if (_viewMode == ViewMode.AllGrid)
            {
                statusText.text = $"Playing all {effects.Length} VFX simultaneously  |  Click any item on the left to focus";
                return;
            }
            if (_focusPlayer == null || _focusPlayer.asset == null)
            {
                statusText.text = "";
                return;
            }
            var fx = _focusPlayer.asset;
            int f = _focusPlayer.CurrentFrame;
            string phase = (fx.frames != null && f >= 0 && f < fx.frames.Length) ? fx.frames[f].phase : "";
            statusText.text = $"State: {_focusPlayer.State}  |  Frame: {f}/{Mathf.Max(fx.FrameCount - 1, 0)}  |  Phase: {phase}";
        }
    }
}
