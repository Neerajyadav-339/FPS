using UnityEngine;

public class PlayerCamaraControll : MonoBehaviour
{
    private InputSystem_Actions playerCamaraControlles;
    public float mouseSensitivity = 100f;
    public float heightCamara = 5f;    
    public float distanceCamara = 2f;
    public Transform player;
    public float xRotation = 0f;
    public float yRotation = 0f;

    private PlayerMovementScript playerMovement;
    private Camera playerCamera;
    private AudioListener playerAudioListener;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        playerCamaraControlles = new InputSystem_Actions();
        playerMovement = GetComponentInParent<PlayerMovementScript>();
        playerCamera = GetComponent<Camera>();
        playerAudioListener = GetComponentInParent<AudioListener>();
    }

    /* public void OnEnable()
     {
         if (playerMovement != null && playerMovement.IsOwner)
         {
             playerCamaraControlles.Enable();
             playerCamera.enabled = true;

         }
     }
     public void OnDisable()
     {
         playerCamaraControlles.Disable();

         if (playerCamera != null)
         {
             playerCamera.enabled = false;
         }
     }*/
    public void SetCameraOwner(bool isOwner)
    {
        playerCamera.enabled = isOwner;

        if (playerAudioListener != null) 
        { 
         playerAudioListener.enabled = isOwner;
        }

        if (isOwner)
        {
            playerCamaraControlles.Enable();
        }
        else
        {
            playerCamaraControlles.Disable();
        }
    }
    void LateUpdate()
    {
        if (playerMovement == null)
            return;
        if (!playerMovement.IsOwner)
            return;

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
