using UnityEngine;

[CreateAssetMenu(
    fileName = "NewTreasureDefinition",
    menuName = "Rob The Nest/Treasure Definition"
)]
public class TreasureDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string treasureName = "Treasure";

    [Header("Gameplay")]
    [SerializeField] private int scoreValue = 10;
    [SerializeField] private float carryWeight = 1f;

    [Header("Spawning")]
    [SerializeField, Min(1)] private int spawnWeight = 10;

    [Header("Appearance")]
    [SerializeField] private GameObject treasurePrefab;

    public string TreasureName => treasureName;
    public int ScoreValue => scoreValue;
    public float CarryWeight => carryWeight;
    public int SpawnWeight => spawnWeight;
    public GameObject TreasurePrefab => treasurePrefab;

    // Prevents invalid treasure configuration values.
    private void OnValidate()
    {
        scoreValue = Mathf.Max(1, scoreValue);
        carryWeight = Mathf.Max(0.1f, carryWeight);
        spawnWeight = Mathf.Max(1, spawnWeight);
    }
}