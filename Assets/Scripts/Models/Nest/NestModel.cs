using UnityEngine;

public class NestModel : MonoBehaviour
{
    [Header("Nest Identity")]
    [SerializeField] private PlayerTeam team = PlayerTeam.None;

    public PlayerTeam Team => team;
}