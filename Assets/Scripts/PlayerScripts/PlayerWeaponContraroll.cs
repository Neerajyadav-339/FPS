using Unity.Netcode;
using Unity.Netcode.Components;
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
    private float localNextShotTime = 0f;

    private void Awake()
    {
        interctActions = new InputSystem_Actions();
        weaponAnimation = GetComponent<Animator>();

        ISShootingHash = Animator.StringToHash("IsShooting");
        ISHoldingWeaponHash = Animator.StringToHash("IsHoldingWeapon");
        ISReloadingHash = Animator.StringToHash("IsReloading");

        // Automatically finds WeaponHolder inside the Mixamo rig if not dragged in Inspector
        if (holder == null)
        {
            Transform foundHolder = FindChildRecursive(transform, "WeaponHolder");
            if (foundHolder != null)
            {
                holder = foundHolder.gameObject;
            }
        }
    }

    public Transform GetWeaponHolder()
    {
        if (holder != null)
            return holder.transform;

        Transform foundHolder = FindChildRecursive(transform, "WeaponHolder");
        if (foundHolder != null)
        {
            holder = foundHolder.gameObject;
            return holder.transform;
        }

        return transform;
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

    public override void OnDestroy()
    {
        base.OnDestroy();
        interctActions?.Dispose();
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        // PICKUP
        if (interctActions.Player.Interact.WasPressedThisFrame() && currentWeapon != null && !isHoldingWeapon)
        {
            currentWeaponNetworkObject = currentWeapon.GetComponent<NetworkObject>();

            if (currentWeaponNetworkObject != null && currentWeaponNetworkObject.IsSpawned)
            {
                RequestPickupRpc(currentWeaponNetworkObject.NetworkObjectId);
            }
            else
            {
                Debug.LogWarning("Weapon is not spawned on the network!");
            }
        }

        // DROP
        if (interctActions.Player.Droup.WasPressedThisFrame() && currentWeapon != null && isHoldingWeapon)
        {
            if (currentWeaponNetworkObject == null)
                currentWeaponNetworkObject = currentWeapon.GetComponent<NetworkObject>();

            if (currentWeaponNetworkObject != null && currentWeaponNetworkObject.IsSpawned)
            {
                RequestDropRpc(currentWeaponNetworkObject.NetworkObjectId);
            }
        }

        // SHOOT
        if (currentWeapon != null && currentWeaponScript != null && currentWeaponNetworkObject != null &&
            isHoldingWeapon && interctActions.Player.Attack.IsPressed())
        {
            if (Time.time >= localNextShotTime)
            {
                localNextShotTime = Time.time + Mathf.Max(currentWeaponScript.FireRate, 0.05f);
                RequestShootRpc(currentWeaponNetworkObject.NetworkObjectId);
            }

            weaponAnimation.SetBool(ISShootingHash, true);
        }
        else
        {
            weaponAnimation.SetBool(ISShootingHash, false);
        }

        // RELOAD
        if (currentWeapon != null && currentWeaponScript != null && currentWeaponNetworkObject != null &&
            isHoldingWeapon && interctActions.Player.Reload.WasPressedThisFrame())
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

        if (collision.gameObject.CompareTag("Wepon") && !isHoldingWeapon)
        {
            currentWeapon = collision.gameObject;
        }
    }

    public void OnCollisionExit(Collision collision)
    {
        if (!IsOwner)
            return;

        if (collision.gameObject == currentWeapon && !isHoldingWeapon)
        {
            currentWeapon = null;
        }
    }

    // =========================================================
    // PICKUP REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestPickupRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning("Requested weapon not found on server!");
            return;
        }

        NetworkObject playerNetworkObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(senderID);

        if (playerNetworkObject == null)
        {
            Debug.LogWarning("Player NetworkObject not found!");
            return;
        }

        float distance = Vector3.Distance(playerNetworkObject.transform.position, weaponNetworkObject.transform.position);

        if (distance > 3f)
        {
            Debug.LogWarning($"Client {senderID} is too far from the weapon!");
            return;
        }

        Weapons weaponScript = weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null)
        {
            Debug.LogWarning("Requested object is not a weapon!");
            return;
        }

        if (weaponScript.IsBeingHeld())
        {
            Debug.LogWarning($"Weapon {weaponNetworkObject.name} is already being held!");
            return;
        }

        PlayerWeaponContraroll playerWeaponController = playerNetworkObject.GetComponent<PlayerWeaponContraroll>();

        if (playerWeaponController == null)
        {
            Debug.LogWarning("Player weapon controller not found!");
            return;
        }

        ServerPickupWeapon(weaponNetworkObject, weaponScript, playerWeaponController, senderID);
    }

    // =========================================================
    // SERVER PICKUP
    // =========================================================

    private void ServerPickupWeapon(
        NetworkObject weaponNetworkObject,
        Weapons weaponScript,
        PlayerWeaponContraroll playerWeaponController,
        ulong senderID)
    {
        if (!IsServer)
            return;

        // Parent to the root Player NetworkObject; WeaponHandFollower locks it to WeaponHolder on all clients
        if (!weaponNetworkObject.TrySetParent(playerWeaponController.NetworkObject, false))
        {
            Debug.LogError($"Failed to parent {weaponNetworkObject.name} to Player. Check Auto Object Parent Sync on the weapon's NetworkObject.");
            return;
        }

        weaponScript.SetWeaponHolder(senderID);

        // Fallback if WeaponHandFollower is not yet attached to this weapon
        if (weaponNetworkObject.GetComponent<WeaponHandFollower>() == null)
        {
            Transform weaponHolder = playerWeaponController.GetWeaponHolder();
            weaponNetworkObject.transform.position = weaponHolder.position;
            weaponNetworkObject.transform.rotation = weaponHolder.rotation;

            Rigidbody weaponRigidbody = weaponNetworkObject.GetComponent<Rigidbody>();
            if (weaponRigidbody != null) weaponRigidbody.isKinematic = true;

            Collider weaponCollider = weaponNetworkObject.GetComponent<Collider>();
            if (weaponCollider != null) weaponCollider.enabled = false;
        }

        ConfirmPickupRpc(
            weaponNetworkObject.NetworkObjectId,
            RpcTarget.Single(playerWeaponController.OwnerClientId, RpcTargetUse.Temp)
        );
    }

    // =========================================================
    // PICKUP CONFIRMATION
    // =========================================================

    [Rpc(SendTo.SpecifiedInParams)]
    private void ConfirmPickupRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning("Picked-up weapon not found on client!");
            return;
        }

        currentWeapon = weaponNetworkObject.gameObject;
        currentWeaponNetworkObject = weaponNetworkObject;
        currentWeaponScript = currentWeapon.GetComponent<Weapons>();

        isHoldingWeapon = true;
        weaponAnimation.SetBool(ISHoldingWeaponHash, true);

        Debug.Log("Pickup confirmed for owner: " + currentWeapon.name);
    }

    // =========================================================
    // DROP REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestDropRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
        {
            Debug.LogWarning("Drop request: weapon not found on server!");
            return;
        }

        Weapons weaponScript = weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null || !weaponScript.IsHeldBy(senderID))
        {
            Debug.LogWarning($"Client {senderID} does not hold this weapon!");
            return;
        }

        NetworkObject playerNetworkObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(senderID);

        weaponNetworkObject.TryRemoveParent(true);
        weaponScript.SetWeaponHolder(ulong.MaxValue);

        // Place dropped weapon slightly in front of the player so it doesn't collide with their BoxCollider
        if (playerNetworkObject != null)
        {
            Vector3 dropPos = playerNetworkObject.transform.position +
                              playerNetworkObject.transform.forward * 1.2f +
                              Vector3.up * 1.0f;
            Quaternion dropRot = playerNetworkObject.transform.rotation;

            NetworkTransform weaponNetTransform = weaponNetworkObject.GetComponent<NetworkTransform>();
            if (weaponNetTransform != null && weaponNetTransform.enabled)
            {
                weaponNetTransform.Teleport(dropPos, dropRot, weaponNetworkObject.transform.localScale);
            }
            else
            {
                weaponNetworkObject.transform.SetPositionAndRotation(dropPos, dropRot);
            }
        }

        if (weaponNetworkObject.GetComponent<WeaponHandFollower>() == null)
        {
            Rigidbody weaponRigidbody = weaponNetworkObject.GetComponent<Rigidbody>();
            if (weaponRigidbody != null) weaponRigidbody.isKinematic = false;

            Collider weaponCollider = weaponNetworkObject.GetComponent<Collider>();
            if (weaponCollider != null) weaponCollider.enabled = true;
        }

        ConfirmDropRpc(weaponNetworkObject.NetworkObjectId, RpcTarget.Single(senderID, RpcTargetUse.Temp));
    }

    // =========================================================
    // DROP CONFIRMATION
    // =========================================================

    [Rpc(SendTo.SpecifiedInParams)]
    private void ConfirmDropRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        if (currentWeaponNetworkObject != null && currentWeaponNetworkObject.NetworkObjectId == weaponNetworkObjectId)
        {
            currentWeapon = null;
            currentWeaponScript = null;
            currentWeaponNetworkObject = null;

            isHoldingWeapon = false;
            weaponAnimation.SetBool(ISHoldingWeaponHash, false);

            Debug.Log("Drop confirmed for owner.");
        }
    }

    // =========================================================
    // SHOOT REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestShootRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
            return;

        Weapons weaponScript = weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null || !weaponScript.IsHeldBy(senderID))
            return;

        if (Time.time < nextAllowedShotTime)
            return;

        nextAllowedShotTime = Time.time + weaponScript.FireRate;
        weaponScript.Shoot();
    }

    // =========================================================
    // RELOAD REQUEST
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestReloadRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
            return;

        Weapons weaponScript = weaponNetworkObject.GetComponent<Weapons>();

        if (weaponScript == null || !weaponScript.IsHeldBy(senderID))
            return;

        if (weaponScript.CurrentAmmo >= weaponScript.MagazineSize)
            return;

        weaponScript.Reload();
    }

    private Transform FindChildRecursive(Transform root, string targetName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == targetName)
                return child;
        }
        return null;
    }
}