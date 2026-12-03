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
    [SerializeField] private float slamLift = 0.58f;
    [SerializeField, Min(0.1f)] private float slamLiftScale = 0.89f;
    [SerializeField] private float slamDrop = -0.65f;
    [SerializeField, Min(0.1f)] private float slamImpactScale = 1.18f;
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

    public void Prepare(EnemyAttackType attack, float progress)
    {
        float amount = preparation.Evaluate(progress);
        bool slam = attack == EnemyAttackType.CenterSlam;
        SetPose((slam ? Vector2.up * slamLift : pullback) * amount,
            pullbackLean * amount, Mathf.LerpUnclamped(1f, slam ? slamLiftScale : pullbackScale, amount), Direction(attack));
    }

    public void WindUp(EnemyAttackType attack, float progress)
    {
        ShowStrike(attack, strike.Evaluate(progress));
    }

    internal void PrepareDoubleStrikeFollowUp(float progress)
    {
        float amount = preparation.Evaluate(progress);
        var leftImpactOffset = new Vector2(-lunge.x, lunge.y);
        SetPose(Vector2.LerpUnclamped(leftImpactOffset, pullback, amount),
            Mathf.LerpUnclamped(-lungeLean, pullbackLean, amount),
            Mathf.LerpUnclamped(lungeScale, pullbackScale, amount), 1);
    }

    public void Impact(EnemyAttackType attack)
    {
        ShowStrike(attack, 1f);
    }

    public void Recover(EnemyAttackType attack, float progress)
    {
        float amount = 1f - recoil.Evaluate(progress);
        bool slam = attack == EnemyAttackType.CenterSlam;
        SetPose((slam ? Vector2.up * slamDrop : lunge) * amount, lungeLean * amount,
            Mathf.LerpUnclamped(1f, slam ? slamImpactScale : lungeScale, amount), Direction(attack));
    }

    public void ResetPose()
    {
        SetPose(Vector2.zero, 0f, 1f, 1);
    }

    private void ShowStrike(EnemyAttackType attack, float amount)
    {
        bool slam = attack == EnemyAttackType.CenterSlam;
        SetPose(Vector2.LerpUnclamped(slam ? Vector2.up * slamLift : pullback,
                slam ? Vector2.up * slamDrop : lunge, amount),
            Mathf.LerpUnclamped(pullbackLean, lungeLean, amount),
            Mathf.LerpUnclamped(slam ? slamLiftScale : pullbackScale, slam ? slamImpactScale : lungeScale, amount),
            Direction(attack));
    }

    private static int Direction(EnemyAttackType attack) => attack switch
    {
        EnemyAttackType.LeftSweep => -1,
        EnemyAttackType.RightSweep => 1,
        _ => 0
    };

    private void SetPose(Vector2 offset, float lean, float scale, int side)
    {
        transform.localPosition = restPosition + new Vector3(side * offset.x, offset.y);
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, side * lean);
        transform.localScale = restScale * scale;
    }
}
