using UnityEngine;
using Unity.Netcode;

public class PlayerMovementScript : NetworkBehaviour
{
    private InputSystem_Actions playerControlles;
    public Animator playerAnimection;
    public float moveSpeed = 5f;
    public float jumpForce = 5f;
    public float sprintSpeed = 10f;
    public Rigidbody playerRB;
    public bool isoffGround = true;

    private PlayerCamaraControll playerCamara;
   
    
    void Awake()
    {
        playerControlles = new InputSystem_Actions();

        playerRB = GetComponent<Rigidbody>();
        playerAnimection = GetComponent<Animator>();
        playerCamara = GetComponentInChildren<PlayerCamaraControll>();
    }

    //private void OnEnable()
    //{
    //    if (IsOwner)
    //    {
    //        playerControlles.Enable();
    //    }

    //}
    //private void OnDisable()
    //{
    //    if (IsOwner) 
    //    {
    //        playerControlles.Disable();
    //    }
    //}
    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            playerControlles.Enable();
        }
        if (playerCamara != null)
        {
            playerCamara.SetCameraOwner(IsOwner);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            playerControlles.Disable();
        }
        if (playerCamara != null)
        {
            playerCamara.SetCameraOwner(false);
        }

    }
    public override void OnDestroy()
    {
        playerControlles.Dispose();
    }
    void Update()
    { if (!IsOwner)
            return;// Cheack if the given command from the Owner or not  
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();
        if (playerControlles.Player.Sprint.IsPressed() && playerInput.magnitude > 0)
            {
            PSprint(); 
            }
        else
            {
            CharMovement();
            }

        if (playerControlles.Player.Jump.triggered && !isoffGround)
        {
            Jump();
        }
        else
        {
            playerAnimection.SetBool("Jump_b", false);
        }

       
          
        
    }
    public virtual void CharMovement()
    {         
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();
        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;
        Vector3 playermoveDirection = transform.forward * verticalInput;
        transform.Translate(playermoveDirection * moveSpeed * Time.deltaTime, Space.World);
        transform.Rotate(new Vector3(0f, horizontalInput, 0f));
        playerAnimection.SetFloat("Speed_f", playerInput.magnitude);
        playerAnimection.SetBool("Static_b",false);
       


    }

    // Abstraction of the jump functionality into a separate method
    public void Jump()
    {
        playerRB.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        playerAnimection.SetBool("Jump_b", true);

        isoffGround = true;
    }
 
    public void PSprint()
    {
       
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();
        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;
        Vector3 moveDirection = transform.forward * verticalInput;
        transform.Translate(moveDirection * sprintSpeed * Time.deltaTime, Space.World);
        transform.Rotate(new Vector3(0f, horizontalInput, 0f));
        playerAnimection.SetFloat("Speed_f",10f);
        playerAnimection.SetBool("Static_b", false);

    }
    public void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isoffGround = false;
        }
    } 
    
}
