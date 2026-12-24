using UnityEngine;

[CreateAssetMenu(
    fileName = "ToolUseMotion",
    menuName = "Get A Room/Tools/Use Motion Profile"
)]
public class ToolUseMotionProfile : ScriptableObject
{
    [SerializeField, Min(0.01f)]
    private float duration = 0.25f;

    [SerializeField]
    private Vector3 positionOffset =
        new Vector3(0f, 0.025f, -0.065f);

    [SerializeField]
    private Vector3 rotationOffset =
        new Vector3(-10f, 0f, 5f);

    [SerializeField]
    private AnimationCurve motionCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.2f, 1f),
            new Keyframe(1f, 0f)
        );

    public float Duration => duration;

    public Vector3 PositionOffset => positionOffset;
    public Vector3 RotationOffset => rotationOffset;

    public float Evaluate(float progress)
    {
        return Mathf.Clamp01(
            motionCurve.Evaluate(
                Mathf.Clamp01(progress)
            )
        );
    }
}