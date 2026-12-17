using UnityEngine;
using Unity.Netcode;

public class PlayerTeam : NetworkBehaviour
{
    [Header("Optional Team Visual Marker (e.g. Overhead Dot/Armband)")]
    [SerializeField] private Renderer[] teamIndicatorRenderers;
    [SerializeField] private Color redTeamColor = new Color(0.9f, 0.2f, 0.2f);
    [SerializeField] private Color blueTeamColor = new Color(0.2f, 0.45f, 0.95f);

    private readonly NetworkVariable<byte> networkTeam = new NetworkVariable<byte>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public TeamType Team => (TeamType)networkTeam.Value;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        networkTeam.OnValueChanged += HandleTeamChanged;

        if (IsServer && networkTeam.Value == 0 && TeamLobbyManager.Instance != null)
        {
            networkTeam.Value = (byte)TeamLobbyManager.Instance.GetPlayerTeam(OwnerClientId);
        }

        ApplyTeamVisuals(Team);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        networkTeam.OnValueChanged -= HandleTeamChanged;
    }

    public void SetTeamOnServer(TeamType newTeam)
    {
        if (IsServer)
        {
            networkTeam.Value = (byte)newTeam;
        }
    }

    private void HandleTeamChanged(byte previousValue, byte newValue)
    {
        ApplyTeamVisuals((TeamType)newValue);
    }

    private void ApplyTeamVisuals(TeamType team)
    {
        if (teamIndicatorRenderers == null || teamIndicatorRenderers.Length == 0)
            return;

        Color targetColor = team == TeamType.TeamRed ? redTeamColor :
                            team == TeamType.TeamBlue ? blueTeamColor : Color.white;

        foreach (Renderer rend in teamIndicatorRenderers)
        {
            if (rend != null)
            {
                rend.material.color = targetColor;
            }
        }
    }
}
