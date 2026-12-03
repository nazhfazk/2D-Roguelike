using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CorridorTraversal : MonoBehaviour
{
    [SerializeField] private PauseController pause;
    [SerializeField] private Transform corridor;
    [SerializeField] private SpriteRenderer distantWall;
    [SerializeField] private Sprite alternateWall;
    [SerializeField] private Image siltVeil;
    [SerializeField] private bool sandboxKeyboardTest;
    [SerializeField, Min(0.1f)] private float stepDuration = 1.2f;
    [SerializeField, Min(1f)] private float approachScale = 1.85f;
    [SerializeField, Range(0.1f, 0.6f)] private float revealFraction = 0.28f;
    [SerializeField, Range(0f, 0.95f)] private float veilStart = 0.66f;
    [SerializeField, Min(0f)] private float alignmentDuration = 0.3f;
    [SerializeField] private Vector2 alignmentOffset = new Vector2(2.05f, 1.55f);

    private Vector3 restingScale;
    private Transform departureView;
    private Vector3 departurePosition;
    private Vector3 departureScale;
    private Vector3 alignmentShift;
    private float alignmentTime;
    private Sprite originalWall;
    private Sprite departureWall;
    private Sprite destinationWall;
    private Action<bool> onFinished;
    private Action onMasked;
    private float elapsed;
    private bool moving;
    private bool switched;

    public bool IsTraversing => moving;

    private void Awake()
    {
        if (siltVeil != null)
        {
            siltVeil.raycastTarget = false;
            SetVeil(0f);
        }

        if (corridor == null || distantWall == null || distantWall.sprite == null || siltVeil == null)
        {
            Debug.LogError("Corridor traversal needs a forward pivot, a distant plate sprite, and a silt veil.", this);
            enabled = false;
            return;
        }

        restingScale = corridor.localScale;
        originalWall = distantWall.sprite;
    }

    // A null destination uses the plate authored in the scene. False reports interruption.
    public bool TryBeginTraversal(Sprite destination, Action<bool> completion,
        Transform junction = null, int direction = 0, Action masked = null)
    {
        if (!isActiveAndEnabled || moving || originalWall == null)
            return false;

        departureWall = distantWall.sprite;
        destinationWall = destination != null ? destination : originalWall;
        onFinished = completion;
        onMasked = masked;
        departureView = junction != null ? junction : corridor;
        departurePosition = departureView.localPosition;
        departureScale = departureView.localScale;
        alignmentTime = junction != null && direction != 0 ? alignmentDuration : 0f;
        alignmentShift = junction != null && direction != 0
            ? new Vector3(-Mathf.Sign(direction) * alignmentOffset.x, -alignmentOffset.y, 0f)
            : Vector3.zero;
        switched = false;
        elapsed = 0f;
        moving = true;
        return true;
    }

    public void CancelTraversal()
    {
        if (moving)
            Finish(false);
    }

    // Immediate arrival after a rejected or interrupted animation. Safe while disabled.
    public bool TryApplyDestination(Sprite destination)
    {
        if (moving || originalWall == null || corridor == null || distantWall == null || siltVeil == null)
            return false;

        Sprite plate = destination != null ? destination : originalWall;
        if (plate == null)
            return false;

        corridor.localScale = restingScale;
        distantWall.sprite = plate;
        SetVeil(0f);
        return true;
    }

    private void OnDisable()
    {
        CancelTraversal();
    }

    private void Update()
    {
        if (pause != null && pause.BlocksGameplay)
            return;

        if (!moving)
        {
            if (sandboxKeyboardTest && Keyboard.current?.wKey.wasPressedThisFrame == true)
                TryBeginTraversal(distantWall.sprite == originalWall ? alternateWall : originalWall, null);
            return;
        }

        elapsed += Time.deltaTime;
        if (elapsed < alignmentTime)
        {
            departureView.localPosition = departurePosition +
                alignmentShift * Mathf.SmoothStep(0f, 1f, elapsed / alignmentTime);
            return;
        }

        float forwardElapsed = elapsed - alignmentTime;
        float pushDuration = stepDuration * (1f - revealFraction);
        if (forwardElapsed < pushDuration)
        {
            float progress = forwardElapsed / pushDuration;
            float scale = Mathf.Lerp(1f, approachScale, Mathf.SmoothStep(0f, 1f, progress));
            departureView.localScale = departureScale * scale;
            departureView.localPosition = departurePosition + alignmentShift * scale;
            SetVeil(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(veilStart, 1f, progress)));
            return;
        }

        if (!switched)
        {
            // Render the swap fully masked while keeping the original traversal clock.
            SetVeil(1f);
            RestoreDepartureTransform();
            distantWall.sprite = destinationWall;
            switched = true;
            var masked = onMasked;
            onMasked = null;
            masked?.Invoke();
            return;
        }

        float reveal = Mathf.InverseLerp(pushDuration, stepDuration, forwardElapsed);
        SetVeil(1f - Mathf.SmoothStep(0f, 1f, reveal));
        if (reveal >= 1f)
            Finish(true);
    }

    private void Finish(bool arrived)
    {
        moving = false;
        RestoreDepartureTransform();
        if (!arrived && distantWall != null)
            distantWall.sprite = departureWall;
        if (siltVeil != null)
            SetVeil(0f);

        var completion = onFinished;
        onFinished = null;
        onMasked = null;
        departureView = null;
        departureWall = null;
        destinationWall = null;
        completion?.Invoke(arrived);
    }

    private void RestoreDepartureTransform()
    {
        if (departureView == null)
            return;

        departureView.localPosition = departurePosition;
        departureView.localScale = departureScale;
    }

    private void SetVeil(float alpha)
    {
        Color color = siltVeil.color;
        color.a = alpha;
        siltVeil.color = color;
    }
}
