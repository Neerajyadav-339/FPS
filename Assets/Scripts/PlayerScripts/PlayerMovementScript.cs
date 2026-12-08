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
        if (IsOwner)
        {
            playerControlles.Enable();
            if (playerRB != null) playerRB.isKinematic = false;
        }
        else
        {
            playerControlles.Disable();
            if (playerRB != null) playerRB.isKinematic = true;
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

        HandleStanceInputs();

        if (isStanding)
        {
            if (playerControlles.Player.Sprint.IsPressed() && playerInput.sqrMagnitude > 0.01f)
            {
                PSprint(playerInput);
            }
            else
            {
                CharMovement(playerInput);
            }
        }
        else if (isCrouching)
        {
            CrouchWalk(playerInput);
        }
        else if (isProne)
        {
            ProneMovement(playerInput);
        }

        // Keep stance animator parameters synced every frame
        playerAnimection.SetBool(crouchHash, isCrouching);
        playerAnimection.SetBool(proneHash, isProne);
        playerAnimection.SetBool(jumpHash, isoffGround);

        if (playerControlles.Player.Throw.WasPressedThisFrame())
        {
            Throw();
            playerAnimection.SetBool(throwHash, true);
        }
        else
        {
            playerAnimection.SetBool(throwHash, false);
        }
    }

    private void HandleStanceInputs()
    {
        // Toggle Crouch
        if (playerControlles.Player.Crouch.WasPressedThisFrame())
        {
            if (isCrouching)
                SetStance(standing: true, crouching: false, prone: false);
            else
                SetStance(standing: false, crouching: true, prone: false);
        }
        // Toggle Prone
        else if (playerControlles.Player.Prone.WasPressedThisFrame())
        {
            if (isProne)
                SetStance(standing: true, crouching: false, prone: false);
            else
                SetStance(standing: false, crouching: false, prone: true);
        }
        // Jump: stands up if crouched/prone, or jumps if already standing
        else if (playerControlles.Player.Jump.WasPressedThisFrame())
        {
            if (!isStanding)
            {
                SetStance(standing: true, crouching: false, prone: false);
            }
            else if (!isoffGround)
            {
                Jump();
            }
        }
        // Pressing Sprint automatically stands up
        else if (playerControlles.Player.Sprint.WasPressedThisFrame() && !isStanding)
        {
            SetStance(standing: true, crouching: false, prone: false);
        }
    }

    private void SetStance(bool standing, bool crouching, bool prone)
    {
        isStanding = standing;
        isCrouching = crouching;
        isProne = prone;
    }

    public virtual void CharMovement(Vector2 playerInput)
    {
        Vector3 moveDir = transform.forward * playerInput.y + transform.right * playerInput.x;
        transform.Translate(moveDir * moveSpeed * Time.deltaTime, Space.World);

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, playerInput.sqrMagnitude < 0.01f);
    }

    public void Jump()
    {
        if (playerRB != null)
        {
            playerRB.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        isoffGround = true;
    }

    public void PSprint(Vector2 playerInput)
    {
        Vector3 moveDir = transform.forward * playerInput.y + transform.right * playerInput.x;
        transform.Translate(moveDir * sprintSpeed * Time.deltaTime, Space.World);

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
        Vector3 moveDir = transform.forward * playerInput.y + transform.right * playerInput.x;
        transform.Translate(moveDir * (moveSpeed / 2f) * Time.deltaTime, Space.World);

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, playerInput.sqrMagnitude < 0.01f);
    }

    public void ProneMovement(Vector2 playerInput)
    {
        Vector3 moveDir = transform.forward * playerInput.y + transform.right * playerInput.x;
        transform.Translate(moveDir * (moveSpeed / 4f) * Time.deltaTime, Space.World);

        playerAnimection.SetFloat(speedHash, playerInput.magnitude);
        playerAnimection.SetBool(staticHash, playerInput.sqrMagnitude < 0.01f);
    }
}