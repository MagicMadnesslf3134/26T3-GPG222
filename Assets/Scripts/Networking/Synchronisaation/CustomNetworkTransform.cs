using System;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class CustomNetworkTransform : NetworkBehaviour
{
    [Header("Synchronisation Settings")]
    [SerializeField] private float sendInterval = 0.1f;
    [SerializeField] private float positionThreshold = 0.01f;
    [SerializeField] private float rotationThreshold = 0.5f;

    [Header("Interpolation Settings")]
    [SerializeField] private float interpolationDuration = 0.1f;

    private float nextSendTime;

    private Vector3 previousSamplePosition;
    private Quaternion previousSampleRotation;

    private Vector3 interpolationStartPosition;
    private Quaternion interpolationStartRotation;

    private Vector3 targetPosition;
    private Quaternion targetRotation;

    private float interpolationElapsedTime;

    private bool isInterpolating;
    private bool wasMoving;

    public struct TransformSnapshot :
        INetworkSerializable,
        IEquatable<TransformSnapshot>
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public uint TeleportSequence;

        // Initialises a snapshot containing authoritative transform data.
        public TransformSnapshot(
            Vector3 position,
            Quaternion rotation,
            uint teleportSequence)
        {
            Position = position;
            Rotation = rotation;
            TeleportSequence = teleportSequence;
        }

        // Serialises transform data for network transmission.
        public void NetworkSerialize<T>(
            BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Rotation);
            serializer.SerializeValue(ref TeleportSequence);
        }

        // Determines whether two transform snapshots are identical.
        public bool Equals(TransformSnapshot other)
        {
            return Position.Equals(other.Position) &&
                   Rotation.Equals(other.Rotation) &&
                   TeleportSequence == other.TeleportSequence;
        }
    }

    private NetworkVariable<TransformSnapshot> networkTransform =
        new NetworkVariable<TransformSnapshot>(
            new TransformSnapshot(
                Vector3.zero,
                Quaternion.identity,
                0
            ),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // Initialises authoritative transform synchronisation on spawn.
    public override void OnNetworkSpawn()
    {
        isInterpolating = false;
        wasMoving = false;

        if (IsServer)
        {
            PublishTransform();

            previousSamplePosition = transform.position;
            previousSampleRotation = transform.rotation;

            nextSendTime = Time.unscaledTime + sendInterval;
        }
        else
        {
            networkTransform.OnValueChanged += HandleTransformChanged;

            ApplyTransform(networkTransform.Value);
        }
    }

    // Processes authoritative publication or local interpolation.
    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsServer)
        {
            UpdateAuthoritativeTransform();
        }
        else
        {
            UpdateInterpolation();
        }
    }

    // Evaluates whether the authoritative transform requires publication.
    private void UpdateAuthoritativeTransform()
    {
        if (Time.unscaledTime < nextSendTime)
            return;

        nextSendTime = Time.unscaledTime + sendInterval;

        Vector3 currentPosition = transform.position;
        Quaternion currentRotation = transform.rotation;

        TransformSnapshot previousSnapshot =
            networkTransform.Value;

        bool positionChanged =
            Vector3.Distance(
                currentPosition,
                previousSnapshot.Position
            ) >= positionThreshold;

        bool rotationChanged =
            Quaternion.Angle(
                currentRotation,
                previousSnapshot.Rotation
            ) >= rotationThreshold;

        bool isMoving =
            !currentPosition.Equals(previousSamplePosition) ||
            !currentRotation.Equals(previousSampleRotation);

        bool movementStopped = wasMoving && !isMoving;

        if (positionChanged ||
            rotationChanged ||
            movementStopped)
        {
            PublishTransform();
        }

        previousSamplePosition = currentPosition;
        previousSampleRotation = currentRotation;

        wasMoving = isMoving;
    }

    // Publishes the current authoritative transform snapshot.
    private void PublishTransform()
    {
        networkTransform.Value = new TransformSnapshot(
            transform.position,
            transform.rotation,
            networkTransform.Value.TeleportSequence
        );
    }

    // Processes a newly received authoritative transform snapshot.
    private void HandleTransformChanged(
        TransformSnapshot previousSnapshot,
        TransformSnapshot currentSnapshot)
    {
        if (IsServer)
            return;

        if (previousSnapshot.TeleportSequence !=
            currentSnapshot.TeleportSequence)
        {
            ApplyTransform(currentSnapshot);
            return;
        }

        BeginInterpolation(currentSnapshot);
    }

    // Establishes interpolation targets from the latest snapshot.
    private void BeginInterpolation(TransformSnapshot snapshot)
    {
        interpolationStartPosition = transform.position;
        interpolationStartRotation = transform.rotation;

        targetPosition = snapshot.Position;
        targetRotation = snapshot.Rotation;

        interpolationElapsedTime = 0f;
        isInterpolating = true;
    }

    // Smoothly approaches the latest authoritative transform.
    private void UpdateInterpolation()
    {
        if (!isInterpolating)
            return;

        interpolationElapsedTime += Time.unscaledDeltaTime;

        float progress = Mathf.Clamp01(
            interpolationElapsedTime / interpolationDuration
        );

        Vector3 interpolatedPosition = Vector3.Lerp(
            interpolationStartPosition,
            targetPosition,
            progress
        );

        Quaternion interpolatedRotation = Quaternion.Slerp(
            interpolationStartRotation,
            targetRotation,
            progress
        );

        transform.SetPositionAndRotation(
            interpolatedPosition,
            interpolatedRotation
        );

        if (progress >= 1f)
        {
            isInterpolating = false;
        }
    }

    // Immediately applies a snapshot without interpolation.
    private void ApplyTransform(TransformSnapshot snapshot)
    {
        isInterpolating = false;
        interpolationElapsedTime = 0f;

        targetPosition = snapshot.Position;
        targetRotation = snapshot.Rotation;

        transform.SetPositionAndRotation(
            snapshot.Position,
            snapshot.Rotation
        );
    }

    // Immediately repositions an object across the server and clients.
    public void Teleport(
        Vector3 position,
        Quaternion rotation)
    {
        if (!IsSpawned || !IsServer)
            return;

        transform.SetPositionAndRotation(
            position,
            rotation
        );

        uint teleportSequence = unchecked(
            networkTransform.Value.TeleportSequence + 1u
        );

        networkTransform.Value = new TransformSnapshot(
            position,
            rotation,
            teleportSequence
        );

        previousSamplePosition = position;
        previousSampleRotation = rotation;

        wasMoving = false;

        nextSendTime = Time.unscaledTime + sendInterval;
    }

    // Removes network subscriptions and clears interpolation state.
    public override void OnNetworkDespawn()
    {
        networkTransform.OnValueChanged -= HandleTransformChanged;

        isInterpolating = false;
        wasMoving = false;
    }

    // Prevents invalid synchronisation and interpolation settings.
    private void OnValidate()
    {
        sendInterval = Mathf.Max(0.01f, sendInterval);

        positionThreshold = Mathf.Max(
            0.001f,
            positionThreshold
        );

        rotationThreshold = Mathf.Clamp(
            rotationThreshold,
            0.01f,
            180f
        );

        interpolationDuration = Mathf.Max(
            0.01f,
            interpolationDuration
        );
    }
}