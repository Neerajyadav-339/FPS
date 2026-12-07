
using UnityEngine;
using Unity.Netcode;

public class PlayerCamaraControll : NetworkBehaviour
{
    private InputSystem_Actions playerCamaraControlles;

    private Camera playerCamera;
    private AudioListener playerAudioListener;

    public float mouseSensitivity = 100f;
    public float heightCamara = 5f;
    public float distanceCamara = 2f;

    private Transform player;

    public float xRotation = 0f;
    public float yRotation = 0f;

    void Awake()
    {
        playerCamaraControlles = new InputSystem_Actions();

        playerCamera = GetComponent<Camera>();
        playerAudioListener = GetComponent<AudioListener>();

        // Cameras are enabled only after ownership is checked.
        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerAudioListener != null)
            playerAudioListener.enabled = false;
    }

    public override void OnNetworkSpawn()
    {
        bool isLocalPlayer = IsOwner;

        if (playerCamera != null)
            playerCamera.enabled = isLocalPlayer;

        if (playerAudioListener != null)
            playerAudioListener.enabled = isLocalPlayer;

        if (isLocalPlayer)
        {
            player = NetworkObject.transform;

            playerCamaraControlles.Enable();

            Debug.Log(
                "CAMERA ENABLED | OwnerID: " +
                OwnerClientId +
                " | LocalID: " +
                NetworkManager.Singleton.LocalClientId
            );
        }
        else
        {
            playerCamaraControlles.Disable();

            Debug.Log(
                "REMOTE CAMERA DISABLED | OwnerID: " +
                OwnerClientId
            );
        }
    }

    public override void OnNetworkDespawn()
    {
        playerCamaraControlles.Disable();

        if (playerCamera != null)
            playerCamera.enabled = false;

        if (playerAudioListener != null)
            playerAudioListener.enabled = false;
    }

    void LateUpdate()
    {
        if (!IsOwner || player == null)
            return;
        if (Time.frameCount % 120 == 0)
        {
            Debug.Log(
                "LOOK INPUT CHECK | OwnerID: " + OwnerClientId +
                " | Look: " +
                playerCamaraControlles.Player.Look.ReadValue<Vector2>()
            );
        }
        LookMovement();
    }

    public void LookMovement()
    {
        Vector2 lookInput =
            playerCamaraControlles.Player.Look.ReadValue<Vector2>();

        float mouseX =
            lookInput.x * mouseSensitivity * Time.deltaTime;

        float mouseY =
            lookInput.y * mouseSensitivity * Time.deltaTime;

        player.Rotate(Vector3.up * mouseX);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -40f, 60f);

        transform.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        transform.localPosition =
            new Vector3(0f, heightCamara, -distanceCamara);
    }
}
