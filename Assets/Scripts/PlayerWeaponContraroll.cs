using Unity.Netcode;
using UnityEngine;

public class PlayerWeaponContraroll : NetworkBehaviour
{
    public InputSystem_Actions interctActions;
    public Animator weaponAnimation;

    public GameObject currentWeapon;
    [SerializeField] private Weapons currentWeaponScript;
    private NetworkObject currentWeaponNetworkObject;

    public GameObject holder;

    public PlayerMovementScript playerMovementScript;
    public bool isHoldingWeapon = false;

    private int ISHoldingWeaponHash;
    private int ISShootingHash;
    private int ISReloadingHash;

    private float nextAllowedShotTime = 0f;

    void Start()
    {
        weaponAnimation = GetComponent<Animator>();

        ISShootingHash = Animator.StringToHash("IsShooting");
        ISHoldingWeaponHash = Animator.StringToHash("IsHoldingWeapon");
        ISReloadingHash = Animator.StringToHash("IsReloading");
    }

    void Awake()
    {
        interctActions = new InputSystem_Actions();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            interctActions.Enable();
            Debug.Log("Weapon controls enabled for owner.");
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            interctActions.Disable();
        }
    }

    void Update()
    {
        if (!IsOwner)
            return;

        // PICKUP
        if (interctActions.Player.Interact.WasPressedThisFrame() &&
            currentWeapon != null &&
            !isHoldingWeapon)
        {
            currentWeaponNetworkObject = currentWeapon.GetComponent<NetworkObject>();

            if (currentWeaponNetworkObject != null &&
                currentWeaponNetworkObject.IsSpawned)
            {
                RequestPickupRpc(currentWeaponNetworkObject.NetworkObjectId);
            }
            else
            {
                Debug.LogWarning("Weapon is not spawned on the network!");
            }
        }

        // DROP
        if (interctActions.Player.Droup.WasPressedThisFrame() &&
            currentWeapon != null &&
            isHoldingWeapon)
        {
            currentWeaponNetworkObject =
                currentWeapon.GetComponent<NetworkObject>();

            if (currentWeaponNetworkObject != null &&
                currentWeaponNetworkObject.IsSpawned)
            {
                RequestDropRpc(currentWeaponNetworkObject.NetworkObjectId);
            }
        }

        // SHOOT
        if (currentWeapon != null &&
            currentWeaponScript != null &&
            isHoldingWeapon &&
            interctActions.Player.Attack.IsPressed())
        {
            RequestShootRpc(currentWeaponNetworkObject.NetworkObjectId);

            weaponAnimation.SetBool(ISShootingHash, true);
        }
        else
        {
            weaponAnimation.SetBool(ISShootingHash, false);
        }

        // RELOAD
        if (currentWeapon != null &&
            currentWeaponScript != null &&
            isHoldingWeapon &&
            interctActions.Player.Reload.WasPressedThisFrame())
        {
            RequestReloadRpc(currentWeaponNetworkObject.NetworkObjectId);

            weaponAnimation.SetBool(ISReloadingHash, true);
        }
        else
        {
            weaponAnimation.SetBool(ISReloadingHash, false);
        }
    }

    // =========================================================
    // LOCAL WEAPON DETECTION
    // =========================================================

    public void OnCollisionEnter(Collision collision)
    {
        if (!IsOwner)
            return;

        if (collision.gameObject.CompareTag("Wepon") &&
            !isHoldingWeapon)
        {
            currentWeapon = collision.gameObject;
        }
    }

    public void OnCollisionExit(Collision collision)
    {
        if (!IsOwner)
            return;

        if (collision.gameObject == currentWeapon &&
            !isHoldingWeapon)
        {
            currentWeapon = null;
        }
    }

    // =========================================================
    // PICKUP REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestPickupRpc(
        ulong weaponNetworkObjectId,
        RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
            weaponNetworkObjectId,
            out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning("Requested weapon not found on server!");
            return;
        }

        NetworkObject playerNetworkObject =
            NetworkManager.SpawnManager.GetPlayerNetworkObject(senderID);

        if (playerNetworkObject == null)
        {
            Debug.LogWarning("Player NetworkObject not found!");
            return;
        }

        float distance = Vector3.Distance(
            playerNetworkObject.transform.position,
            weaponNetworkObject.transform.position);

        if (distance > 3f)
        {
            Debug.LogWarning(
                $"Client {senderID} is too far from the weapon!");
            return;
        }

        Weapons weaponScript =
            weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null)
        {
            Debug.LogWarning("Requested object is not a weapon!");
            return;
        }

        if (weaponScript.IsBeingHeld())
        {
            Debug.LogWarning(
                $"Weapon {weaponNetworkObject.name} is already being held!");
            return;
        }

        Debug.Log(
            $"Client {senderID} requested weapon: " +
            weaponNetworkObject.name);

        weaponScript.SetWeaponHolder(senderID);

        PlayerWeaponContraroll playerWeaponController =
            playerNetworkObject.GetComponent<PlayerWeaponContraroll>();

        if (playerWeaponController == null)
        {
            Debug.LogWarning("Player weapon controller not found!");
            return;
        }

        ServerPickupWeapon(
            weaponNetworkObject,
            playerWeaponController);
    }

    // =========================================================
    // SERVER PICKUP
    // =========================================================

    private void ServerPickupWeapon(
        NetworkObject weaponNetworkObject,
        PlayerWeaponContraroll playerWeaponController)
    {
        if (!IsServer)
            return;

        Transform weaponHolder =
            playerWeaponController.holder.transform;

        weaponNetworkObject.TrySetParent(
            playerWeaponController.NetworkObject);

        weaponNetworkObject.transform.position =
            weaponHolder.position;

        weaponNetworkObject.transform.rotation =
            weaponHolder.rotation *
            Quaternion.Euler(0, 180, 0);

        Rigidbody weaponRigidbody =
            weaponNetworkObject.GetComponent<Rigidbody>();

        if (weaponRigidbody != null)
            weaponRigidbody.isKinematic = true;

        Collider weaponCollider =
            weaponNetworkObject.GetComponent<Collider>();

        if (weaponCollider != null)
            weaponCollider.enabled = false;

        ConfirmPickupRpc(
            weaponNetworkObject.NetworkObjectId,
            RpcTarget.Single(
                playerWeaponController.OwnerClientId,
                RpcTargetUse.Temp));
    }

    // =========================================================
    // PICKUP CONFIRMATION
    // =========================================================

    [Rpc(SendTo.SpecifiedInParams)]
    private void ConfirmPickupRpc(
        ulong weaponNetworkObjectId,
        RpcParams rpcParams = default)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
            weaponNetworkObjectId,
            out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning(
                "Picked-up weapon not found on client!");
            return;
        }

        currentWeapon =
            weaponNetworkObject.gameObject;

        currentWeaponNetworkObject =
            weaponNetworkObject;

        currentWeaponScript =
            currentWeapon.GetComponent<Weapons>();

        isHoldingWeapon = true;

        weaponAnimation.SetBool(
            ISHoldingWeaponHash,
            true);

        Debug.Log(
            "Pickup confirmed for owner: " +
            currentWeapon.name);
    }

    // =========================================================
    // DROP REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestDropRpc(
        ulong weaponNetworkObjectId,
        RpcParams rpcParams = default)
    {
        ulong senderID =
            rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
            weaponNetworkObjectId,
            out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning(
                "Drop request: weapon not found on server!");
            return;
        }

        Weapons weaponScript =
            weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null)
        {
            Debug.LogWarning(
                "Drop request: object is not a weapon!");
            return;
        }

        if (!weaponScript.IsHeldBy(senderID))
        {
            Debug.LogWarning(
                $"Client {senderID} does not hold this weapon!");
            return;
        }

        Debug.Log(
            $"Client {senderID} requested drop: " +
            weaponNetworkObject.name);

        weaponNetworkObject.TryRemoveParent();

        Rigidbody weaponRigidbody =
            weaponNetworkObject.GetComponent<Rigidbody>();

        if (weaponRigidbody != null)
            weaponRigidbody.isKinematic = false;

        Collider weaponCollider =
            weaponNetworkObject.GetComponent<Collider>();

        if (weaponCollider != null)
            weaponCollider.enabled = true;

        weaponScript.SetWeaponHolder(
            ulong.MaxValue);

        ConfirmDropRpc(
            weaponNetworkObject.NetworkObjectId,
            RpcTarget.Single(
                senderID,
                RpcTargetUse.Temp));
    }

    // =========================================================
    // DROP CONFIRMATION
    // =========================================================

    [Rpc(SendTo.SpecifiedInParams)]
    private void ConfirmDropRpc(
        ulong weaponNetworkObjectId,
        RpcParams rpcParams = default)
    {
        if (currentWeaponNetworkObject != null &&
            currentWeaponNetworkObject.NetworkObjectId ==
            weaponNetworkObjectId)
        {
            currentWeapon = null;
            currentWeaponScript = null;
            currentWeaponNetworkObject = null;

            isHoldingWeapon = false;

            weaponAnimation.SetBool(
                ISHoldingWeaponHash,
                false);

            Debug.Log(
                "Drop confirmed for owner.");
        }
    }

    // =========================================================
    // SHOOT REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestShootRpc(
        ulong weaponNetworkObjectId,
        RpcParams rpcParams = default)
    {
        ulong senderID =
            rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
            weaponNetworkObjectId,
            out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning(
                "Shoot request: weapon not found on server!");
            return;
        }

        Weapons weaponScript =
            weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null)
        {
            Debug.LogWarning(
                "Shoot request: object is not a weapon!");
            return;
        }

        if (!weaponScript.IsHeldBy(senderID))
        {
            Debug.LogWarning(
                $"Client {senderID} does not hold this weapon!");
            return;
        }

        if (Time.time < nextAllowedShotTime)
            return;

        nextAllowedShotTime =
            Time.time + weaponScript.FireRate;

        Debug.Log(
            $"SERVER SHOOT ACCEPTED: Client {senderID} fired " +
            weaponNetworkObject.name);

        weaponScript.Shoot();
    }

    // =========================================================
    // RELOAD REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestReloadRpc(
        ulong weaponNetworkObjectId,
        RpcParams rpcParams = default)
    {
        ulong senderID =
            rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
            weaponNetworkObjectId,
            out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning(
                "Reload request: weapon not found on server!");
            return;
        }

        Weapons weaponScript =
            weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null)
        {
            Debug.LogWarning(
                "Reload request: object is not a weapon!");
            return;
        }

        if (!weaponScript.IsHeldBy(senderID))
        {
            Debug.LogWarning(
                $"Client {senderID} does not hold this weapon!");
            return;
        }

        if (weaponScript.CurrentAmmo >=
            weaponScript.MagazineSize)
        {
            return;
        }

        Debug.Log(
            $"SERVER RELOAD ACCEPTED: Client {senderID} reloading " +
            weaponNetworkObject.name);

        weaponScript.Reload();
    }
}