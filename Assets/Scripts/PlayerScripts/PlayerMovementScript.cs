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
    public bool isCrouching = true;
    public bool isStanding = true;
    public bool isProne = true;

    // Animator parameter hashes for performance optimization
    private int jumpHash;
    private int speedHash;
    private int staticHash;
    private int throwHash;
    private int takeingDamageHash;
    private int crouchHash;
    private int proneHash;

    void Start()
    {
        playerRB = GetComponent<Rigidbody>();
        playerAnimection = GetComponent<Animator>();

        jumpHash = Animator.StringToHash("Jump_b");
        speedHash = Animator.StringToHash("Speed_f");
        staticHash = Animator.StringToHash("Static_b");
        throwHash = Animator.StringToHash("Throw_b");
        takeingDamageHash = Animator.StringToHash("TakeingDamage_b");
        crouchHash = Animator.StringToHash("Crouch_b");
        proneHash = Animator.StringToHash("Prone_b");
    }

    void Awake()
    {
        playerControlles = new InputSystem_Actions();
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log( 
            "PLAYER SPAWNED | " +
            "OwnerClientId: " + OwnerClientId +
            " | IsOwner: " + IsOwner +
            " | IsServer: " + IsServer +
            " | LocalClientId: " + NetworkManager.Singleton.LocalClientId
        );

        if (IsOwner)
        {
            playerControlles.Enable();

            Debug.Log("MOVEMENT INPUT ENABLED FOR CLIENT: " + NetworkManager.Singleton.LocalClientId);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            playerControlles.Disable();
        }
    }

    void Update()
    {
        // Only the owning client controls this player
        if (!IsOwner)
            return;

        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();

        // TEMPORARY GAMEPAD DEBUG
        if (Time.frameCount % 120 == 0)
        {
            Debug.Log(
                "GAMEPAD CHECK | Devices: " +
                UnityEngine.InputSystem.InputSystem.devices.Count +
                " | Gamepad: " +
                (UnityEngine.InputSystem.Gamepad.current != null)
            );
        }
        // Movement standing / walking
        if (isStanding)
        {
            if (playerControlles.Player.Sprint.IsPressed())
            {
                PSprint();
            }
            else
            {
                CharMovement();
            }

            isCrouching = false;
            isProne = false;

            playerAnimection.SetBool(crouchHash, false);
            playerAnimection.SetBool(proneHash, false);
        }
        else if (isCrouching)
        {
            // Movement crouch walking
            if (playerControlles.Player.Crouch.IsPressed())
            {
                CrouchWalk();
                playerAnimection.SetBool(crouchHash, true);
            }
            else
            {
                playerAnimection.SetBool(crouchHash, false);
            }

            isProne = false;
            isStanding = false;
        }
        else if (isProne)
        {
            // Movement prone walking
            if (playerControlles.Player.Prone.IsPressed())
            {
                ProneMovement();
                playerAnimection.SetBool(proneHash, true);
            }
            else
            {
                playerAnimection.SetBool(proneHash, false);
            }

            isStanding = false;
            isCrouching = false;
        }

        if (playerControlles.Player.Jump.triggered && !isoffGround)
        {
            Jump();
        }
        else
        {
            playerAnimection.SetBool(jumpHash, false);
        }

        if (playerControlles.Player.Throw.triggered)
        {
            Throw();
            playerAnimection.SetBool(throwHash, true);
        }
        else
        {
            playerAnimection.SetBool(throwHash, false);
        }

        WalkingBool();
    }

    public virtual void CharMovement()
    {
 
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();

        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;

        Vector3 playermoveDirection =
            transform.forward * verticalInput +
            transform.right * horizontalInput;

        transform.Translate(
            playermoveDirection * moveSpeed * Time.deltaTime,
            Space.World
        );

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, false);
    }

    public void Jump()
    {
        playerRB.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        playerAnimection.SetBool(jumpHash, true);

        isoffGround = true;
    }

    public void PSprint()
    {
        Debug.Log(
    "SPRINT | OwnerID: " +
    OwnerClientId +
    " | LocalID: " +
    NetworkManager.Singleton.LocalClientId
);
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();

        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;

        Vector3 moveDirection =
            transform.forward * verticalInput +
            transform.right * horizontalInput;

        transform.Translate(
            moveDirection * sprintSpeed * Time.deltaTime,
            Space.World
        );

        playerAnimection.SetFloat(speedHash, 10f);
        playerAnimection.SetBool(staticHash, false);
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (!IsOwner)
            return;

        if (collision.gameObject.CompareTag("Ground"))
        {
            isoffGround = false;
        }
    }

    public void Throw()
    {
        Debug.Log("Throw action triggered");
    }

    public void TakeingDamage()
    {
        playerAnimection.SetBool(takeingDamageHash, true);
    }

    public void CrouchWalk()
    {
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();

        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;

        Vector3 moveDirection =
            transform.forward * verticalInput +
            transform.right * horizontalInput;

        transform.Translate(
            moveDirection * (moveSpeed / 2) * Time.deltaTime,
            Space.World
        );

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, false);
    }

    public void ProneMovement()
    {
        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();

        float horizontalInput = playerInput.x;
        float verticalInput = playerInput.y;

        Vector3 moveDirection =
            transform.forward * verticalInput +
            transform.right * horizontalInput;

        transform.Translate(
            moveDirection * (moveSpeed / 4) * Time.deltaTime,
            Space.World
        );

        playerAnimection.SetBool(staticHash, false);
    }

    public void WalkingBool()
    {
        if (playerControlles.Player.Crouch.WasPressedThisFrame())
        {
            isStanding = false;
            isCrouching = true;
            isProne = false;
        }
        else if (playerControlles.Player.Prone.WasPressedThisFrame())
        {
            isStanding = false;
            isCrouching = false;
            isProne = true;
        }
        else if (
            playerControlles.Player.Jump.WasPressedThisFrame() ||
            (playerControlles.Player.Move.IsPressed() && !isStanding)
        )
        {
            isStanding = true;
            isCrouching = false;
            isProne = false;
        }
    }
}