using UnityEngine;

public class PlayerModel : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float baseMoveSpeed = 5f;
    [SerializeField] private float gravity = -20f;

    [Header("Carrying Movement")]
    [SerializeField] private float speedReductionPerWeight = 0.05f;
    [SerializeField] private float minimumSpeedMultiplier = 0.35f;

    private float carriedWeight;

    public float BaseMoveSpeed => baseMoveSpeed;
    public float Gravity => gravity;

    public float SpeedReductionPerWeight =>
        speedReductionPerWeight;

    public float MinimumSpeedMultiplier =>
        minimumSpeedMultiplier;

    public float CarriedWeight => carriedWeight;

    // Records the weight of the player's currently carried treasure.
    public void SetCarriedWeight(float weight)
    {
        carriedWeight = Mathf.Max(0f, weight);
    }

    // Prevents invalid movement settings in the Inspector.
    private void OnValidate()
    {
        baseMoveSpeed = Mathf.Max(0f, baseMoveSpeed);
        gravity = Mathf.Min(0f, gravity);

        speedReductionPerWeight =
            Mathf.Max(0f, speedReductionPerWeight);

        minimumSpeedMultiplier =
            Mathf.Clamp01(minimumSpeedMultiplier);
    }
}