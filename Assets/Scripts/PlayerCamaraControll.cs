using Unity.VisualScripting;
using UnityEngine;
using Unity.Netcode;

public class PlayerCamaraControll : NetworkBehaviour
{
    private InputSystem_Actions playerCamaraControlles;
    public float mouseSensitivity = 100f;
    public float heightCamara = 5f;    
    public float distanceCamara = 2f;
    public Transform player;
    public float xRotation = 0f;
    public float yRotation = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        playerCamaraControlles = new InputSystem_Actions();
    }

    public void OnEnable()
    {
        playerCamaraControlles.Enable();
    }
    public void OnDisable()
    {
        playerCamaraControlles.Disable();
    }
    void LateUpdate()
    {
        if (!IsOwner)
        {
            return;
        }
        LookMovement();
    }
    public void LookMovement()
    {
        Vector2 lookInput = playerCamaraControlles.Player.Look.ReadValue<Vector2>();
        float mouseX = lookInput.x * mouseSensitivity * Time.deltaTime;
        float mouseY = lookInput.y * mouseSensitivity * Time.deltaTime;
        player.Rotate(Vector3.up * mouseX);

        xRotation -= mouseY;
        
        xRotation = Mathf.Clamp(xRotation, -40f, 60f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        transform.localPosition = new Vector3(0f, heightCamara, -distanceCamara);
    }
}
