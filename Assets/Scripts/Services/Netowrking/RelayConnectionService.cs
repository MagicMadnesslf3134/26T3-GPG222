using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Netcode.Transports.UTP;

public class RelayConnectionService : MonoBehaviour
{
    private const string ConnectionType = "dtls";

    private Task initialisationTask;

    public bool IsAuthenticated =>
        UnityServices.State ==
            ServicesInitializationState.Initialized &&
        AuthenticationService.Instance.IsSignedIn;

    // Initialises Unity Gaming Services and authenticates the player.
    public async Task InitialiseAsync()
    {
        if (IsAuthenticated)
            return;

        if (initialisationTask == null)
        {
            initialisationTask =
                InitialiseServicesAsync();
        }

        try
        {
            await initialisationTask;
        }
        finally
        {
            initialisationTask = null;
        }
    }

    // Establishes an authenticated connection to Unity Gaming Services.
    private async Task InitialiseServicesAsync()
    {
        if (UnityServices.State !=
            ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance
                .SignInAnonymouslyAsync();
        }

        Debug.Log("UNITY SERVICES INITIALISED");
        Debug.Log("ANONYMOUS AUTHENTICATION SUCCESSFUL");
    }

    // Creates a Relay allocation and configures the host transport.
    public async Task<string> CreateRelayAsync(
        int totalPlayers,
        UnityTransport transport)
    {
        if (transport == null)
        {
            throw new ArgumentNullException(
                nameof(transport)
            );
        }

        if (totalPlayers < 2 || totalPlayers > 4)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalPlayers)
            );
        }

        await InitialiseAsync();

        int maximumConnections = totalPlayers - 1;

        Allocation allocation =
            await RelayService.Instance
                .CreateAllocationAsync(maximumConnections);

        string joinCode =
            await RelayService.Instance
                .GetJoinCodeAsync(allocation.AllocationId);

        transport.SetRelayServerData(
            AllocationUtils.ToRelayServerData(
                allocation,
                ConnectionType
            )
        );

        Debug.Log("RELAY ALLOCATION CREATED");

        return joinCode;
    }

    // Joins an existing Relay allocation and configures the client transport.
    public async Task JoinRelayAsync(
        string joinCode,
        UnityTransport transport)
    {
        if (transport == null)
        {
            throw new ArgumentNullException(
                nameof(transport)
            );
        }

        if (string.IsNullOrWhiteSpace(joinCode))
        {
            throw new ArgumentException(
                "A join code is required.",
                nameof(joinCode)
            );
        }

        string validatedCode =
            joinCode.Trim().ToUpperInvariant();

        await InitialiseAsync();

        JoinAllocation allocation =
            await RelayService.Instance
                .JoinAllocationAsync(validatedCode);

        transport.SetRelayServerData(
            AllocationUtils.ToRelayServerData(
                allocation,
                ConnectionType
            )
        );

        Debug.Log("RELAY ALLOCATION JOINED");
    }

    // Verifies authentication independently of the networking session.
    [ContextMenu("Test Unity Services")]
    private async void TestUnityServices()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "Enter Play Mode before testing Unity Services."
            );

            return;
        }

        try
        {
            await InitialiseAsync();

            Debug.Log(
                $"AUTHENTICATION TEST | " +
                $"Authenticated: {IsAuthenticated}"
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}