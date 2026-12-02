using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CorridorTraversal : MonoBehaviour
{
    [SerializeField] private Transform corridor;
    [SerializeField] private SpriteRenderer distantWall;
    [SerializeField] private Sprite alternateWall;
    [SerializeField] private Image siltVeil;
    [SerializeField] private bool sandboxKeyboardTest;
    [SerializeField, Min(0.1f)] private float stepDuration = 1.2f;
    [SerializeField, Min(1f)] private float approachScale = 1.85f;
    [SerializeField, Range(0.1f, 0.6f)] private float revealFraction = 0.28f;
    [SerializeField, Range(0f, 0.95f)] private float veilStart = 0.66f;

    private Vector3 restingScale;
    private Sprite originalWall;
    private Sprite departureWall;
    private Sprite destinationWall;
    private Action<bool> onFinished;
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
    public bool TryBeginTraversal(Sprite destination, Action<bool> completion)
    {
        if (!isActiveAndEnabled || moving || originalWall == null)
            return false;

        departureWall = distantWall.sprite;
        destinationWall = destination != null ? destination : originalWall;
        onFinished = completion;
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

    private void OnDisable()
    {
        CancelTraversal();
    }

    private void Update()
    {
        if (!moving)
        {
            if (sandboxKeyboardTest && Keyboard.current?.wKey.wasPressedThisFrame == true)
                TryBeginTraversal(distantWall.sprite == originalWall ? alternateWall : originalWall, null);
            return;
        }

        elapsed += Time.deltaTime;
        float pushDuration = stepDuration * (1f - revealFraction);
        if (elapsed < pushDuration)
        {
            float progress = elapsed / pushDuration;
            float scale = Mathf.Lerp(1f, approachScale, Mathf.SmoothStep(0f, 1f, progress));
            corridor.localScale = restingScale * scale;
            SetVeil(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(veilStart, 1f, progress)));
            return;
        }

        if (!switched)
        {
            // The two perspective plates only line up at their authored rest scale.
            SetVeil(1f);
            corridor.localScale = restingScale;
            distantWall.sprite = destinationWall;
            switched = true;
            elapsed = pushDuration;
            return;
        }

        float reveal = Mathf.InverseLerp(pushDuration, stepDuration, elapsed);
        SetVeil(1f - Mathf.SmoothStep(0f, 1f, reveal));
        if (reveal >= 1f)
            Finish(true);
    }

    private void Finish(bool arrived)
    {
        moving = false;
        if (corridor != null)
            corridor.localScale = restingScale;
        if (!arrived && distantWall != null)
            distantWall.sprite = departureWall;
        if (siltVeil != null)
            SetVeil(0f);

        var completion = onFinished;
        onFinished = null;
        departureWall = null;
        destinationWall = null;
        completion?.Invoke(arrived);
    }

    private void SetVeil(float alpha)
    {
        Color color = siltVeil.color;
        color.a = alpha;
        siltVeil.color = color;
    }
}
