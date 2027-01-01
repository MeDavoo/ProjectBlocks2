using System;
using UnityEngine;

namespace SpriteFX
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFxPlayer : MonoBehaviour
    {
        public enum PlaybackState
        {
            Stopped,
            Playing,
            StartSection,
            LoopSection,
            EndSection,
            Completed
        }

        public enum CompletionBehavior
        {
            KeepVisible,
            HideSprites,
            DeactivateGameObject,
            DestroyGameObject
        }

        [Header("Effect")]
        public SpriteFxAsset asset;
        public bool playOnStart = true;
        public bool playOnEnable = true;
        public CompletionBehavior onComplete = CompletionBehavior.KeepVisible;
        [HideInInspector] public bool destroyOnComplete = false;
        [Min(0.05f)] public float speedScale = 1f;

        [Tooltip("For effects with start/loop/end sections (portal, black_hole, summon, laser_beam): if true, plays start -> loopCycles -> end automatically.")]
        public bool playSectionsThroughOnce = false;
        [Min(1)] public int loopCycles = 1;
        [Tooltip("Optional auto-stop/end timer in seconds when looping (0 = disabled).")]
        [Min(0f)] public float autoStopAfterSeconds = 0f;

        [Header("Layer Options")]
        [Tooltip("When true and the effect has an additive layer, uses baseNoAddSprites + additive child SpriteRenderer instead of pre-blended palette sprites.")]
        public bool separateAdditiveLayer = true;
        public bool showEmissiveOverlay = true;

        [SerializeField] private SpriteRenderer mainRenderer;
        [SerializeField] private SpriteRenderer addRenderer;
        [SerializeField] private SpriteRenderer emissiveRenderer;

        private float _timer;
        private int _currentFrame;
        private int _rangeStart;
        private int _rangeEnd;
        private bool _rangeLoop;
        private bool _endQueued;
        private bool _hasPlayedSinceEnable;
        private int _completedLoops;
        private float _elapsedPlayTime;
        private PlaybackState _state = PlaybackState.Stopped;

        public PlaybackState State => _state;
        public int CurrentFrame => _currentFrame;
        public bool IsPlaying => _state == PlaybackState.Playing || _state == PlaybackState.StartSection || _state == PlaybackState.LoopSection || _state == PlaybackState.EndSection;

        public event Action<string> OnVfxEvent;
        public event Action OnCompleted;

        private void Awake()
        {
            if (mainRenderer == null)
                mainRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (playOnEnable && asset != null)
            {
                _hasPlayedSinceEnable = true;
                Play(true);
            }
        }

        private void OnDisable()
        {
            _hasPlayedSinceEnable = false;
        }

        private void Start()
        {
            if (playOnStart && !_hasPlayedSinceEnable && asset != null)
            {
                _hasPlayedSinceEnable = true;
                Play(true);
            }
        }

        public void SetLayerRenderers(SpriteRenderer add, SpriteRenderer emissive)
        {
            addRenderer = add;
            emissiveRenderer = emissive;
        }

        public void SetAsset(SpriteFxAsset newAsset, bool autoPlay = true)
        {
            asset = newAsset;
            if (autoPlay && asset != null)
            {
                _hasPlayedSinceEnable = true;
                Play(true);
            }
            else
            {
                Stop();
            }
        }

        public void Play(bool restart = true)
        {
            if (asset == null || asset.FrameCount == 0) return;
            if (mainRenderer == null) mainRenderer = GetComponent<SpriteRenderer>();

            if (!restart && IsPlaying) return;

            _endQueued = false;
            _completedLoops = 0;
            _elapsedPlayTime = 0f;
            if (asset.HasSections)
            {
                if (asset.TryGetTag("start", out var startTag))
                {
                    EnterSection(PlaybackState.StartSection, startTag.from, startTag.to, false);
                }
                else if (asset.TryGetTag("loop", out var loopTag))
                {
                    EnterSection(PlaybackState.LoopSection, loopTag.from, loopTag.to, !playSectionsThroughOnce);
                }
                else if (asset.TryGetTag("end", out var endTag))
                {
                    EnterSection(PlaybackState.EndSection, endTag.from, endTag.to, false);
                }
            }
            else
            {
                EnterSection(PlaybackState.Playing, 0, asset.FrameCount - 1, asset.loop);
            }
        }

        public void TriggerEnd(bool immediate = false)
        {
            if (asset == null) return;
            if (!asset.TryGetTag("end", out var endTag))
            {
                Complete();
                return;
            }

            if (immediate || _state == PlaybackState.LoopSection)
            {
                EnterSection(PlaybackState.EndSection, endTag.from, endTag.to, false);
            }
            else
            {
                _endQueued = true;
            }
        }

        public void Stop()
        {
            _state = PlaybackState.Stopped;
            _timer = 0f;
            _elapsedPlayTime = 0f;
            ClearSprites();
        }

        private void ClearSprites()
        {
            if (mainRenderer != null) mainRenderer.sprite = null;
            if (addRenderer != null)
            {
                addRenderer.sprite = null;
                addRenderer.gameObject.SetActive(false);
            }
            if (emissiveRenderer != null)
            {
                emissiveRenderer.sprite = null;
                emissiveRenderer.gameObject.SetActive(false);
            }
        }

        public void SetFrame(int frameIndex)
        {
            if (asset == null || asset.FrameCount == 0) return;
            if (mainRenderer == null) mainRenderer = GetComponent<SpriteRenderer>();

            int clamped = Mathf.Clamp(frameIndex, 0, asset.FrameCount - 1);
            _currentFrame = clamped;
            ApplyFrame(clamped, emitEvents: false);
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        public void Step(float deltaTime)
        {
            if (!IsPlaying || asset == null || asset.FrameCount == 0 || deltaTime <= 0f) return;

            float dt = deltaTime * speedScale;
            _elapsedPlayTime += dt;
            if (autoStopAfterSeconds > 0f && _elapsedPlayTime >= autoStopAfterSeconds && !_endQueued)
            {
                if (asset.TryGetTag("end", out _))
                {
                    TriggerEnd(false);
                }
                else
                {
                    Complete();
                    return;
                }
            }

            _timer += dt;
            while (IsPlaying)
            {
                float frameSec = Mathf.Max(asset.frames[_currentFrame].durationMs / 1000f, 0.001f);
                if (_timer < frameSec) break;
                _timer -= frameSec;
                AdvanceFrame();
            }
        }

        private void EnterSection(PlaybackState newState, int from, int to, bool loopSection)
        {
            _state = newState;
            _rangeStart = Mathf.Clamp(from, 0, asset.FrameCount - 1);
            _rangeEnd = Mathf.Clamp(to, _rangeStart, asset.FrameCount - 1);
            _rangeLoop = loopSection;
            _currentFrame = _rangeStart;
            _timer = 0f;
            ApplyFrame(_currentFrame, emitEvents: true);
        }

        private void AdvanceFrame()
        {
            if (_currentFrame < _rangeEnd)
            {
                _currentFrame++;
                ApplyFrame(_currentFrame, emitEvents: true);
                return;
            }

            // Reached end of current range
            if (_state == PlaybackState.StartSection)
            {
                if (_endQueued && asset.TryGetTag("end", out var queuedEnd))
                {
                    _endQueued = false;
                    EnterSection(PlaybackState.EndSection, queuedEnd.from, queuedEnd.to, false);
                    return;
                }
                if (asset.TryGetTag("loop", out var loopTag))
                {
                    EnterSection(PlaybackState.LoopSection, loopTag.from, loopTag.to, !playSectionsThroughOnce);
                    return;
                }
                if (asset.TryGetTag("end", out var endTag))
                {
                    EnterSection(PlaybackState.EndSection, endTag.from, endTag.to, false);
                    return;
                }
            }
            else if (_state == PlaybackState.LoopSection)
            {
                _completedLoops++;
                int targetCycles = Mathf.Max(loopCycles, 1);
                bool finishLoop = _endQueued || (playSectionsThroughOnce && _completedLoops >= targetCycles);
                if (finishLoop)
                {
                    _endQueued = false;
                    if (asset.TryGetTag("end", out var endTag))
                    {
                        EnterSection(PlaybackState.EndSection, endTag.from, endTag.to, false);
                        return;
                    }
                    Complete();
                    return;
                }
                _currentFrame = _rangeStart;
                ApplyFrame(_currentFrame, emitEvents: true);
                return;
            }

            if (_rangeLoop)
            {
                _currentFrame = _rangeStart;
                ApplyFrame(_currentFrame, emitEvents: true);
            }
            else
            {
                Complete();
            }
        }

        private void Complete()
        {
            _state = PlaybackState.Completed;
            CompletionBehavior action = destroyOnComplete ? CompletionBehavior.DestroyGameObject : onComplete;
            if (action != CompletionBehavior.KeepVisible)
                ClearSprites();

            OnCompleted?.Invoke();

            if (action == CompletionBehavior.DestroyGameObject)
            {
                if (Application.isPlaying)
                    Destroy(gameObject);
                else
                    DestroyImmediate(gameObject);
            }
            else if (action == CompletionBehavior.DeactivateGameObject)
                gameObject.SetActive(false);
        }

        private void ApplyFrame(int index, bool emitEvents)
        {
            bool useSplitAdd = separateAdditiveLayer && asset.hasAddLayer
                               && asset.baseNoAddSprites != null && index < asset.baseNoAddSprites.Length;

            if (mainRenderer != null)
            {
                var mainPool = useSplitAdd ? asset.baseNoAddSprites : asset.sprites;
                mainRenderer.sprite = (mainPool != null && index < mainPool.Length) ? mainPool[index] : null;
            }

            if (addRenderer != null)
            {
                bool showAdd = useSplitAdd && asset.addSprites != null && index < asset.addSprites.Length;
                addRenderer.gameObject.SetActive(showAdd);
                addRenderer.sprite = showAdd ? asset.addSprites[index] : null;
            }

            if (emissiveRenderer != null)
            {
                bool showEm = showEmissiveOverlay && asset.hasEmissiveLayer
                              && asset.emissiveSprites != null && index < asset.emissiveSprites.Length;
                emissiveRenderer.gameObject.SetActive(showEm);
                emissiveRenderer.sprite = showEm ? asset.emissiveSprites[index] : null;
            }

            if (emitEvents && asset.events != null)
            {
                for (int i = 0; i < asset.events.Length; i++)
                {
                    if (asset.events[i].frame == index)
                        OnVfxEvent?.Invoke(asset.events[i].name);
                }
            }
        }

        // AnimationEvent receiver when using Unity's Animator instead of SpriteFxPlayer
        [UnityEngine.Scripting.Preserve]
        public void OnSpriteFxEvent(string eventName)
        {
            OnVfxEvent?.Invoke(eventName);
        }
    }
}
