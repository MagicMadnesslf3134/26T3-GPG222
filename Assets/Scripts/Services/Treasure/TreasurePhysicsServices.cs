
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TreasurePhysicsService : MonoBehaviour
{
    [Header("Spring Settings")]
    [SerializeField] private float springStrength = 180f;
    [SerializeField] private float springDamper = 45f;
    [SerializeField] private float maximumDistance = 0.05f;

    private Rigidbody treasureRigidbody;

    private readonly Dictionary<ulong, SpringJoint> carryJoints =
        new Dictionary<ulong, SpringJoint>();

    // Retrieves the Rigidbody responsible for the treasure's physics.
    private void Awake()
    {
        treasureRigidbody = GetComponent<Rigidbody>();
    }

    // Creates an independent SpringJoint connecting the treasure to a player.
    public bool Attach(
        ulong clientId,
        Rigidbody anchorRigidbody,
        float weight)
    {
        if (anchorRigidbody == null ||
            carryJoints.ContainsKey(clientId))
            return false;

        treasureRigidbody.mass = Mathf.Max(0.1f, weight);
        treasureRigidbody.isKinematic = false;
        treasureRigidbody.WakeUp();

        SpringJoint joint = gameObject.AddComponent<SpringJoint>();

        joint.connectedBody = anchorRigidbody;
        joint.autoConfigureConnectedAnchor = false;

        joint.anchor = Vector3.zero;
        joint.connectedAnchor = Vector3.zero;

        joint.spring = springStrength;
        joint.damper = springDamper;

        joint.minDistance = 0f;
        joint.maxDistance = maximumDistance;
        joint.enableCollision = false;

        carryJoints.Add(clientId, joint);

        return true;
    }

    
    // Removes only the SpringJoint belonging to the specified player.
    public void Detach(ulong clientId)
    {
        if (!carryJoints.TryGetValue(clientId, out SpringJoint joint))
            return;

        carryJoints.Remove(clientId);

        if (joint != null)
        {
            joint.connectedBody = null;
            Destroy(joint);
        }
    }

    // Removes every remaining carrying connection from the treasure.
    public void DetachAll()
    {
        List<ulong> clientIds =
            new List<ulong>(carryJoints.Keys);

        foreach (ulong clientId in clientIds)
        {
            Detach(clientId);
        }
    }

    // Removes all carrying connections when the treasure is destroyed.
    private void OnDestroy()
    {
        DetachAll();
    }
}
