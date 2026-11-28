using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TreasurePhysicsService : MonoBehaviour
{
    [Header("Spring Joint Settings")]
    [SerializeField] private float springStrength = 180f;
    [SerializeField] private float springDamper = 45f;
    [SerializeField] private float maximumDistance = 0.05f;

    private Rigidbody treasureRigidbody;

    private readonly Dictionary<ulong, SpringJoint> carryJoints =
        new Dictionary<ulong, SpringJoint>();

    private bool isPhysicsPaused;

    private RigidbodyConstraints originalConstraints;
    private Vector3 savedLinearVelocity;
    private Vector3 savedAngularVelocity;

    // Retrieves the treasure's Rigidbody.
    private void Awake()
    {
        treasureRigidbody = GetComponent<Rigidbody>();
    }

    // Creates a spring connection between a player and the treasure.
    public bool Attach(
        ulong clientId,
        Rigidbody anchorRigidbody,
        float weight)
    {
        if (anchorRigidbody == null ||
            carryJoints.ContainsKey(clientId) ||
            isPhysicsPaused)
            return false;

        treasureRigidbody.mass = Mathf.Max(0.1f, weight);
        treasureRigidbody.isKinematic = false;
        treasureRigidbody.WakeUp();

        SpringJoint joint =
            gameObject.AddComponent<SpringJoint>();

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

    // Removes the spring connection belonging to a player.
    public void Detach(ulong clientId)
    {
        if (!carryJoints.TryGetValue(
            clientId,
            out SpringJoint joint))
            return;

        carryJoints.Remove(clientId);

        if (joint != null)
        {
            joint.connectedBody = null;
            Destroy(joint);
        }
    }

    // Removes all active spring connections.
    public void DetachAll()
    {
        List<ulong> clientIds =
            new List<ulong>(carryJoints.Keys);

        foreach (ulong clientId in clientIds)
        {
            Detach(clientId);
        }
    }

    // Freezes treasure physics while preserving its current momentum.
    public void PausePhysics()
    {
        if (isPhysicsPaused ||
            treasureRigidbody == null ||
            treasureRigidbody.isKinematic)
            return;

        originalConstraints =
            treasureRigidbody.constraints;

        savedLinearVelocity =
            treasureRigidbody.linearVelocity;

        savedAngularVelocity =
            treasureRigidbody.angularVelocity;

        treasureRigidbody.linearVelocity = Vector3.zero;
        treasureRigidbody.angularVelocity = Vector3.zero;

        treasureRigidbody.constraints =
            RigidbodyConstraints.FreezeAll;

        isPhysicsPaused = true;
    }

    // Restores the original constraints and optionally restores momentum.
    public void ResumePhysics(bool restoreMomentum = true)
    {
        if (!isPhysicsPaused || treasureRigidbody == null)
            return;

        treasureRigidbody.constraints =
            originalConstraints;

        if (!treasureRigidbody.isKinematic)
        {
            treasureRigidbody.linearVelocity =
                restoreMomentum
                    ? savedLinearVelocity
                    : Vector3.zero;

            treasureRigidbody.angularVelocity =
                restoreMomentum
                    ? savedAngularVelocity
                    : Vector3.zero;

            treasureRigidbody.WakeUp();
        }

        savedLinearVelocity = Vector3.zero;
        savedAngularVelocity = Vector3.zero;

        isPhysicsPaused = false;
    }

    // Removes spring connections when the treasure is destroyed.
    private void OnDestroy()
    {
        DetachAll();
    }
}