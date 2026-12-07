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
    public bool isoffGround = false;
    public bool isCrouching = false;
    public bool isStanding = true;
    public bool isProne = false;

    private int jumpHash;
    private int speedHash;
    private int staticHash;
    private int throwHash;
    private int takeingDamageHash;
    private int crouchHash;
    private int proneHash;

    private void Awake()
    {
        playerControlles = new InputSystem_Actions();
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

    public override void OnNetworkSpawn()
    {
        Debug.Log(
            $"PLAYER SPAWNED | OwnerClientId: {OwnerClientId} | IsOwner: {IsOwner} | IsServer: {IsServer} | LocalClientId: {NetworkManager.Singleton.LocalClientId}"
        );

        if (IsOwner)
        {
            playerControlles.Enable();

            // Ensure physics is active for the owning player (especially on Android client)
            if (playerRB != null)
            {
                playerRB.isKinematic = false;
            }
        }
        else
        {
            playerControlles.Disable();

            // Remote players are driven by OwnerNetworkTransform, not local physics
            if (playerRB != null)
            {
                playerRB.isKinematic = true;
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            playerControlles.Disable();
        }
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        playerControlles?.Dispose();
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        Vector2 playerInput = playerControlles.Player.Move.ReadValue<Vector2>();

        if (Time.frameCount % 120 == 0)
        {
            Debug.Log($"MOVE INPUT CHECK | OwnerID: {OwnerClientId} | Move: {playerInput}");
        }

        if (isStanding)
        {
            if (playerControlles.Player.Sprint.IsPressed())
            {
                PSprint(playerInput);
            }
            else
            {
                CharMovement(playerInput);
            }

            isCrouching = false;
            isProne = false;

            playerAnimection.SetBool(crouchHash, false);
            playerAnimection.SetBool(proneHash, false);
        }
        else if (isCrouching)
        {
            if (playerControlles.Player.Crouch.IsPressed())
            {
                CrouchWalk(playerInput);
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
            if (playerControlles.Player.Prone.IsPressed())
            {
                ProneMovement(playerInput);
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

    public virtual void CharMovement(Vector2 playerInput)
    {
        Vector3 playermoveDirection =
            transform.forward * playerInput.y +
            transform.right * playerInput.x;

        transform.Translate(playermoveDirection * moveSpeed * Time.deltaTime, Space.World);

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, false);
    }

    public void Jump()
    {
        if (playerRB != null)
        {
            playerRB.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        playerAnimection.SetBool(jumpHash, true);
        isoffGround = true;
    }

    public void PSprint(Vector2 playerInput)
    {
        Vector3 moveDirection =
            transform.forward * playerInput.y +
            transform.right * playerInput.x;

        transform.Translate(moveDirection * sprintSpeed * Time.deltaTime, Space.World);

        playerAnimection.SetFloat(speedHash, 10f);
        playerAnimection.SetBool(staticHash, false);
    }

    private void OnCollisionEnter(Collision collision)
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

    public void CrouchWalk(Vector2 playerInput)
    {
        Vector3 moveDirection =
            transform.forward * playerInput.y +
            transform.right * playerInput.x;

        transform.Translate(moveDirection * (moveSpeed / 2f) * Time.deltaTime, Space.World);

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, false);
    }

    public void ProneMovement(Vector2 playerInput)
    {
        Vector3 moveDirection =
            transform.forward * playerInput.y +
            transform.right * playerInput.x;

        transform.Translate(moveDirection * (moveSpeed / 4f) * Time.deltaTime, Space.World);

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