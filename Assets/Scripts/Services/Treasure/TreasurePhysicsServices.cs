using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TreasurePhysicsService : MonoBehaviour
{
    [Header("Spring Settings")]
    [SerializeField] private float springStrength = 180f;
    [SerializeField] private float springDamper = 18f;
    [SerializeField] private float maximumDistance = 0.15f;

    private Rigidbody treasureRigidbody;
    private SpringJoint carryJoint;

    // Retrieves the treasure's Rigidbody for physics-based carrying.
    private void Awake()
    {
        treasureRigidbody = GetComponent<Rigidbody>();
    }

    // Creates a SpringJoint connecting the treasure to the player's carrying anchor.
    public void Attach(Rigidbody anchorRigidbody, float weight)
    {
        if (anchorRigidbody == null)
            return;

        Detach();

        treasureRigidbody.mass = Mathf.Max(0.1f, weight);
        treasureRigidbody.isKinematic = false;
        treasureRigidbody.WakeUp();

        carryJoint = gameObject.AddComponent<SpringJoint>();

        carryJoint.connectedBody = anchorRigidbody;
        carryJoint.autoConfigureConnectedAnchor = false;

        carryJoint.anchor = Vector3.zero;
        carryJoint.connectedAnchor = Vector3.zero;

        carryJoint.spring = springStrength;
        carryJoint.damper = springDamper;

        carryJoint.minDistance = 0f;
        carryJoint.maxDistance = maximumDistance;
        carryJoint.enableCollision = false;
    }

    // Removes the SpringJoint so the treasure can move freely again.
    public void Detach()
    {
        if (carryJoint == null)
            return;

        Destroy(carryJoint);
        carryJoint = null;
    }

    // Removes any remaining carrying connection when the treasure is destroyed.
    private void OnDestroy()
    {
        Detach();
    }
}