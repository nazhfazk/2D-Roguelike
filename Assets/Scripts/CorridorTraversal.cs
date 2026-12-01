using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CorridorTraversal : MonoBehaviour
{
    [SerializeField] private Transform corridor;
    [SerializeField] private SpriteRenderer distantWall;
    [SerializeField] private Sprite alternateWall;
    [SerializeField] private Image siltVeil;
    [SerializeField, Min(0.1f)] private float stepDuration = 1.2f;
    [SerializeField, Min(1f)] private float approachScale = 1.85f;
    [SerializeField, Range(0.1f, 0.6f)] private float revealFraction = 0.28f;
    [SerializeField, Range(0f, 0.95f)] private float veilStart = 0.66f;

    private Vector3 restingScale;
    private Sprite originalWall;
    private float elapsed;
    private bool moving;
    private bool switched;

    private void Awake()
    {
        restingScale = corridor.localScale;
        originalWall = distantWall.sprite;
        SetVeil(0f);
    }

    private void Update()
    {
        if (!moving)
        {
            if (Keyboard.current?.wKey.wasPressedThisFrame != true)
                return;

            moving = true;
            switched = false;
            elapsed = 0f;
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
            corridor.localScale = restingScale;
            distantWall.sprite = distantWall.sprite == originalWall ? alternateWall : originalWall;
            SetVeil(1f);
            switched = true;
            elapsed = pushDuration;
            return;
        }

        float reveal = Mathf.InverseLerp(pushDuration, stepDuration, elapsed);
        SetVeil(1f - Mathf.SmoothStep(0f, 1f, reveal));
        if (reveal >= 1f)
            moving = false;
    }

    private void SetVeil(float alpha)
    {
        Color color = siltVeil.color;
        color.a = alpha;
        siltVeil.color = color;
    }
}
