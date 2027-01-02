using System.Collections;
using UnityEngine;

public class RoomTransitionManager : MonoBehaviour
{
    public static RoomTransitionManager Instance { get; private set; }

    [SerializeField] private CanvasGroup fadeCanvas;
    [SerializeField] private float fadeDuration = 0.35f;
    [Tooltip("How dark the fade gets at its darkest - 1 = fully opaque, 0.7 = a dim see-through tint.")]
    [SerializeField, Range(0f, 1f)] private float maxFadeAlpha = 0.7f;

    private Coroutine _activeFade;

    private void Awake()
    {
        Instance = this;

        // the full-screen fade must never eat mouse input, or the Builder's UI
        // (hover, grab button) stops working while it sits on top
        if (fadeCanvas != null)
        {
            fadeCanvas.blocksRaycasts = false;
            fadeCanvas.interactable = false;
        }
    }

    public void BeginFadeOut()
    {
        if (fadeCanvas == null) return;
        if (_activeFade != null) StopCoroutine(_activeFade);
        _activeFade = StartCoroutine(Fade(fadeCanvas.alpha, maxFadeAlpha));
    }

    public void FinishFadeIn(RoomCameraRig rig, RoomBounds room)
    {
        if (fadeCanvas == null) { rig.EnterRoom(room); return; }
        if (_activeFade != null) StopCoroutine(_activeFade);
        _activeFade = StartCoroutine(CutThenFadeIn(rig, room));
    }

    private IEnumerator CutThenFadeIn(RoomCameraRig rig, RoomBounds room)
    {
        fadeCanvas.alpha = maxFadeAlpha;
        rig.EnterRoom(room);
        yield return null;
        yield return Fade(maxFadeAlpha, 0f);
    }

    public void TransitionTo(RoomCameraRig rig, RoomBounds room)
    {
        if (fadeCanvas == null) { rig.EnterRoom(room); return; }
        if (_activeFade != null) StopCoroutine(_activeFade);
        _activeFade = StartCoroutine(DoTransition(rig, room));
    }

    private IEnumerator DoTransition(RoomCameraRig rig, RoomBounds room)
    {
        yield return Fade(fadeCanvas.alpha, maxFadeAlpha);
        rig.EnterRoom(room);
        yield return new WaitForSeconds(0.1f);
        yield return Fade(maxFadeAlpha, 0f);
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            fadeCanvas.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        fadeCanvas.alpha = to;
    }
}