using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerMovementScript : NetworkBehaviour
{
    public static PlayerMovementScript LocalInstance { get; private set; }
    public static event Action<bool> OnAutoRunChanged;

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

    [Header("Mobile Joystick Sprint & Auto-Run")]
    [Tooltip("How far out the joystick must be pushed (0 to 1) to trigger sprint automatically.")]
    [SerializeField, Range(0.75f, 0.99f)] private float joystickSprintMagnitude = 0.92f;
    [Tooltip("Minimum forward (Y) input so sideways or backward movement doesn't trigger sprint.")]
    [SerializeField, Range(0.5f, 0.95f)] private float joystickSprintForwardMin = 0.80f;
    [Tooltip("Pulling the joystick backward past this value cancels Auto-Run.")]
    [SerializeField, Range(-0.8f, -0.1f)] private float cancelAutoRunBackwardY = -0.25f;

    private bool isAutoRunning;
    public bool IsAutoRunning => isAutoRunning;
    public bool IsSprinting { get; private set; }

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
            LocalInstance = this;
            playerControlles.Enable();
            if (playerRB != null) playerRB.isKinematic = false;
            SetAutoRun(false);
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
            SetAutoRun(false);
            IsSprinting = false;
            playerControlles.Disable();
            if (LocalInstance == this) LocalInstance = null;
        }
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        if (LocalInstance == this) LocalInstance = null;
        playerControlles?.Dispose();
    }

    // Called by the mobile Sprint UI button
    public void ToggleAutoRun()
    {
        if (!IsOwner) return;

        if (!isAutoRunning)
        {
            // Automatically stand up if currently crouching or prone
            if (!isStanding)
            {
                SetStance(standing: true, crouching: false, prone: false);
            }
            SetAutoRun(true);
        }
        else
        {
            SetAutoRun(false);
        }
    }

    public void StopAutoRun()
    {
        if (!IsOwner) return;
        SetAutoRun(false);
    }

    private void SetAutoRun(bool active)
    {
        if (isAutoRunning == active) return;
        isAutoRunning = active;
        OnAutoRunChanged?.Invoke(isAutoRunning);
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        InputAction moveAction = playerControlles.Player.Move;
        Vector2 rawInput = moveAction.ReadValue<Vector2>();

        HandleStanceInputs();

        // Cancel Auto-Run if player pulls joystick backward or enters crouch/prone
        if (isAutoRunning && (rawInput.y < cancelAutoRunBackwardY || !isStanding))
        {
            SetAutoRun(false);
        }

        // Only treat virtual joystick / gamepad as analog (keeps PC WASD walking normally)
        bool isAnalogStick = moveAction.activeControl != null &&
                             !(moveAction.activeControl.device is Keyboard);

        bool joystickMaxSprint = isAnalogStick &&
                                 rawInput.magnitude >= joystickSprintMagnitude &&
                                 rawInput.y >= joystickSprintForwardMin;

        bool keyboardSprint = playerControlles.Player.Sprint.IsPressed() &&
                              rawInput.sqrMagnitude > 0.01f;

        Vector2 finalInput = isAutoRunning
            ? new Vector2(rawInput.x, 1f).normalized
            : rawInput;

        IsSprinting = isStanding && (isAutoRunning || joystickMaxSprint || keyboardSprint);

        if (isStanding)
        {
            if (IsSprinting)
            {
                PSprint(finalInput);
            }
            else
            {
                CharMovement(finalInput);
            }
        }
        else if (isCrouching)
        {
            CrouchWalk(rawInput);
        }
        else if (isProne)
        {
            ProneMovement(rawInput);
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

        if (!standing)
        {
            SetAutoRun(false);
        }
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
