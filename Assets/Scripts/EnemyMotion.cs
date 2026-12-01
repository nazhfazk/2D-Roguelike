using UnityEngine;

public class EnemyMotion : MonoBehaviour
{
    [SerializeField, Min(0f)] private float breathingHeight = 0.045f;
    [SerializeField, Min(0f)] private float breathsPerSecond = 0.85f;
    [SerializeField] private Vector2 pullback = new Vector2(-0.36f, 0.38f);
    [SerializeField] private float pullbackLean = 18f;
    [SerializeField, Min(0.1f)] private float pullbackScale = 0.9f;
    [SerializeField] private Vector2 lunge = new Vector2(0.72f, -0.4f);
    [SerializeField] private float lungeLean = -24f;
    [SerializeField, Min(0.1f)] private float lungeScale = 1.26f;
    [SerializeField] private AnimationCurve preparation = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve strike = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.22f, -0.32f), new Keyframe(0.45f, -0.24f),
        new Keyframe(0.72f, 0.25f, 2.8f, 2.8f), new Keyframe(1f, 1f, 4f, 0f));
    [SerializeField] private AnimationCurve recoil = new AnimationCurve(
        new Keyframe(0f, 0f, 7f, 7f), new Keyframe(0.28f, 1.16f),
        new Keyframe(1f, 1f));

    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 restScale;

    private void Awake()
    {
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        restScale = transform.localScale;
    }

    public void Breathe(float elapsed)
    {
        float rise = Mathf.Sin(elapsed * breathsPerSecond * 2f * Mathf.PI) * breathingHeight;
        SetPose(new Vector2(0f, rise), 0f, 1f, 1);
    }

    public void Prepare(int side, float progress)
    {
        float amount = preparation.Evaluate(progress);
        SetPose(pullback * amount, pullbackLean * amount, Mathf.LerpUnclamped(1f, pullbackScale, amount), side);
    }

    public void WindUp(int side, float progress)
    {
        ShowStrike(side, strike.Evaluate(progress));
    }

    public void Impact(int side)
    {
        ShowStrike(side, 1f);
    }

    public void Recover(int side, float progress)
    {
        float amount = 1f - recoil.Evaluate(progress);
        SetPose(lunge * amount, lungeLean * amount, Mathf.LerpUnclamped(1f, lungeScale, amount), side);
    }

    public void ResetPose()
    {
        SetPose(Vector2.zero, 0f, 1f, 1);
    }

    private void ShowStrike(int side, float amount)
    {
        SetPose(Vector2.LerpUnclamped(pullback, lunge, amount),
            Mathf.LerpUnclamped(pullbackLean, lungeLean, amount),
            Mathf.LerpUnclamped(pullbackScale, lungeScale, amount), side);
    }

    private void SetPose(Vector2 offset, float lean, float scale, int side)
    {
        transform.localPosition = restPosition + new Vector3(side * offset.x, offset.y);
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, side * lean);
        transform.localScale = restScale * scale;
    }
}
