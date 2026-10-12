
using UnityEngine;

public class PlayerModel : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float baseMoveSpeed = 5f;
    [SerializeField] private float gravity = -20f;

    [Header("Player State")]
    [SerializeField] private float carriedWeight = 0f;
    [SerializeField] private float weightPenalty = 0.15f;
    [SerializeField] private float minimumSpeed = 1.5f;

    public float Gravity => gravity;
    public float CarriedWeight => carriedWeight;

    public float CurrentMoveSpeed =>
        Mathf.Max(
            minimumSpeed,
            baseMoveSpeed / (1f + carriedWeight * weightPenalty)
        );

    public void SetCarriedWeight(float weight)
    {
        carriedWeight = Mathf.Max(0f, weight);
    }

    public void ResetCarriedWeight()
    {
        carriedWeight = 0f;
    }
}
