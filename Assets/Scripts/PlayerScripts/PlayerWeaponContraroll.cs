using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerWeaponContraroll : NetworkBehaviour
{
    public static PlayerWeaponContraroll LocalPlayer { get; private set; }

    public InputSystem_Actions interctActions;
    public Animator weaponAnimation;

    public GameObject currentWeapon;
    [SerializeField] private Weapons currentWeaponScript;
    private NetworkObject currentWeaponNetworkObject;

    [Header("Proximity Pickup")]
    [SerializeField] private float pickupRange = 2.8f;
    [SerializeField] private float scanInterval = 0.1f;

    public GameObject holder;
    public PlayerMovementScript playerMovementScript;
    public bool isHoldingWeapon = false;

    [Header("FPS Crosshair Aiming")]
    [SerializeField] private float maxAimDistance = 150f;
    [SerializeField] private LayerMask aimLayerMask = ~0;
    private Camera localCamera;

    private Weapons nearbyWeapon;
    private float nextScanTime = 0f;

    private int ISHoldingWeaponHash;
    private int ISShootingHash;
    private int ISReloadingHash;

    private float nextAllowedShotTime = 0f;
    private float localNextShotTime = 0f;
    private Coroutine reloadAnimCoroutine;

    private void Awake()
    {
        interctActions = new InputSystem_Actions();
        weaponAnimation = GetComponent<Animator>();

        ISShootingHash = Animator.StringToHash("IsShooting");
        ISHoldingWeaponHash = Animator.StringToHash("IsHoldingWeapon");
        ISReloadingHash = Animator.StringToHash("IsReloading");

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
            localCamera = GetComponentInChildren<Camera>(true);
            LocalPlayer = this;
            interctActions.Enable();
            WeaponHUDManager.Instance?.ClearEquippedWeapon();
            WeaponHUDManager.Instance?.HidePickupPrompt();
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            interctActions.Disable();
            if (LocalPlayer == this) LocalPlayer = null;
            WeaponHUDManager.Instance?.HidePickupPrompt();
            WeaponHUDManager.Instance?.ClearEquippedWeapon();
        }
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        interctActions?.Dispose();
    }
    private void UpdateCrosshairTargetColor()
    {
        if (CrosshairUI.Instance == null) return;

        GetCrosshairAimPoint(out bool aimedAtEnemy);
        CrosshairUI.Instance.SetTargetDetected(aimedAtEnemy);
    }

    private Vector3 GetCrosshairAimPoint(out bool aimedAtEnemy)
    {
        aimedAtEnemy = false;

        if (localCamera == null)
            localCamera = GetComponentInChildren<Camera>(true);

        if (localCamera == null)
            return transform.position + transform.forward * maxAimDistance;

        Ray ray = localCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, maxAimDistance, aimLayerMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Vector3 chestPos = transform.position + Vector3.up * 1.4f;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;

            // Ignore your own player body and held weapon
            if (hit.collider.transform.root == transform) continue;

            // Ignore walls or objects sitting behind the player between the camera and character
            if (Vector3.Dot(hit.point - chestPos, localCamera.transform.forward) <= 0.1f) continue;

            PlayerHealth targetHealth = hit.collider.GetComponentInParent<PlayerHealth>();
            if ((targetHealth != null && !targetHealth.IsOwner && !targetHealth.IsDead) ||
                hit.collider.CompareTag("WildAnimal"))
            {
                aimedAtEnemy = true;
            }

            return hit.point;
        }

        return ray.GetPoint(maxAimDistance);
    }
    private void Update()
    {
        if (!IsOwner)
            return;

        UpdateCrosshairTargetColor();

        // Scan for nearby ground weapons when hands are empty
        if (Time.time >= nextScanTime)
        {
            nextScanTime = Time.time + scanInterval;
            ScanForNearbyWeapon();
        }

        // PICKUP (Keyboard / Gamepad)
        if (interctActions.Player.Interact.WasPressedThisFrame())
        {
            RequestPickupNearbyWeapon();
        }

        // DROP (Keyboard / Gamepad)
        if (interctActions.Player.Droup.WasPressedThisFrame())
        {
            RequestDropCurrentWeapon();
        }

        // SHOOT
        if (currentWeapon != null && currentWeaponScript != null && currentWeaponNetworkObject != null &&
            isHoldingWeapon && interctActions.Player.Attack.IsPressed())
        {
            if (Time.time >= localNextShotTime && currentWeaponScript.CurrentAmmo > 0)
            {
                localNextShotTime = Time.time + Mathf.Max(currentWeaponScript.FireRate, 0.05f);
                Vector3 aimPoint = GetCrosshairAimPoint(out _);
                RequestShootRpc(currentWeaponNetworkObject.NetworkObjectId, aimPoint);
                CrosshairUI.Instance?.TriggerShootSpread();
            }

            weaponAnimation.SetBool(ISShootingHash, true);
        }
        else
        {
            weaponAnimation.SetBool(ISShootingHash, false);
        }
    }

    // =========================================================
    // PUBLIC UI HOOKS (Pickup Prompt, Drag-to-Drop, Reload)
    // =========================================================

    public void RequestPickupNearbyWeapon()
    {
        if (!IsOwner || isHoldingWeapon || nearbyWeapon == null)
            return;

        NetworkObject weaponNetObj = nearbyWeapon.GetComponent<NetworkObject>();
        if (weaponNetObj != null && weaponNetObj.IsSpawned)
        {
            RequestPickupRpc(weaponNetObj.NetworkObjectId);
        }
    }

    public void RequestDropCurrentWeapon()
    {
        if (!IsOwner || !isHoldingWeapon || currentWeapon == null)
            return;

        if (currentWeaponNetworkObject == null)
            currentWeaponNetworkObject = currentWeapon.GetComponent<NetworkObject>();

        if (currentWeaponNetworkObject != null && currentWeaponNetworkObject.IsSpawned)
        {
            RequestDropRpc(currentWeaponNetworkObject.NetworkObjectId);
        }
    }

    public void RequestReloadCurrentWeapon()
    {
        if (!IsOwner || !isHoldingWeapon || currentWeaponScript == null || currentWeaponNetworkObject == null)
            return;

        if (currentWeaponScript.CurrentAmmo >= currentWeaponScript.MagazineSize)
            return;

        RequestReloadRpc(currentWeaponNetworkObject.NetworkObjectId);

        if (reloadAnimCoroutine != null) StopCoroutine(reloadAnimCoroutine);
        reloadAnimCoroutine = StartCoroutine(ReloadAnimationRoutine(currentWeaponScript.ReloadSpeed));
    }

    private IEnumerator ReloadAnimationRoutine(float duration)
    {
        weaponAnimation.SetBool(ISReloadingHash, true);
        yield return new WaitForSeconds(Mathf.Max(duration, 0.5f));
        weaponAnimation.SetBool(ISReloadingHash, false);
        reloadAnimCoroutine = null;
    }

    // =========================================================
    // PROXIMITY WEAPON DETECTION
    // =========================================================

    private void ScanForNearbyWeapon()
    {
        if (isHoldingWeapon)
        {
            if (nearbyWeapon != null)
            {
                nearbyWeapon = null;
                WeaponHUDManager.Instance?.HidePickupPrompt();
            }
            return;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1f, pickupRange);
        Weapons closestWeapon = null;
        float closestDistSqr = float.MaxValue;

        foreach (Collider col in hits)
        {
            if (col == null) continue;

            Weapons candidate = col.GetComponentInParent<Weapons>();
            if (candidate == null || candidate.IsBeingHeld())
                continue;

            NetworkObject netObj = candidate.GetComponent<NetworkObject>();
            if (netObj == null || !netObj.IsSpawned)
                continue;

            float distSqr = (candidate.transform.position - transform.position).sqrMagnitude;
            if (distSqr < closestDistSqr)
            {
                closestDistSqr = distSqr;
                closestWeapon = candidate;
            }
        }

        if (closestWeapon != nearbyWeapon)
        {
            nearbyWeapon = closestWeapon;

            if (nearbyWeapon != null)
                WeaponHUDManager.Instance?.ShowPickupPrompt(nearbyWeapon);
            else
                WeaponHUDManager.Instance?.HidePickupPrompt();
        }
    }

    // =========================================================
    // PICKUP REQUEST & CONFIRMATION
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestPickupRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
            return;

        NetworkObject playerNetworkObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(senderID);
        if (playerNetworkObject == null)
            return;

        float distance = Vector3.Distance(playerNetworkObject.transform.position, weaponNetworkObject.transform.position);
        if (distance > pickupRange + 1.0f)
            return;

        Weapons weaponScript = weaponNetworkObject.GetComponent<Weapons>();
        if (weaponScript == null || weaponScript.IsBeingHeld())
            return;

        PlayerWeaponContraroll playerWeaponController = playerNetworkObject.GetComponent<PlayerWeaponContraroll>();
        if (playerWeaponController == null)
            return;

        ServerPickupWeapon(weaponNetworkObject, weaponScript, playerWeaponController, senderID);
    }

    private void ServerPickupWeapon(
        NetworkObject weaponNetworkObject,
        Weapons weaponScript,
        PlayerWeaponContraroll playerWeaponController,
        ulong senderID)
    {
        if (!IsServer)
            return;

        if (!weaponNetworkObject.TrySetParent(playerWeaponController.NetworkObject, false))
        {
            Debug.LogError($"Failed to parent {weaponNetworkObject.name} to Player.");
            return;
        }

        weaponScript.SetWeaponHolder(senderID);

        ConfirmPickupRpc(
            weaponNetworkObject.NetworkObjectId,
            RpcTarget.Single(playerWeaponController.OwnerClientId, RpcTargetUse.Temp)
        );
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void ConfirmPickupRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
            return;

        currentWeapon = weaponNetworkObject.gameObject;
        currentWeaponNetworkObject = weaponNetworkObject;
        currentWeaponScript = currentWeapon.GetComponent<Weapons>();

        isHoldingWeapon = true;
        nearbyWeapon = null;

        weaponAnimation.SetBool(ISHoldingWeaponHash, true);

        WeaponHUDManager.Instance?.HidePickupPrompt();
        WeaponHUDManager.Instance?.SetEquippedWeapon(currentWeaponScript);

        Debug.Log("Pickup confirmed for owner: " + currentWeapon.name);
    }

    // =========================================================
    // DROP REQUEST & CONFIRMATION
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestDropRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        ulong senderID = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(weaponNetworkObjectId, out NetworkObject weaponNetworkObject))
            return;

        Weapons weaponScript = weaponNetworkObject.GetComponent<Weapons>();
        if (weaponScript == null || !weaponScript.IsHeldBy(senderID))
            return;

        NetworkObject playerNetworkObject = NetworkManager.SpawnManager.GetPlayerNetworkObject(senderID);

        weaponNetworkObject.TryRemoveParent(true);
        weaponScript.SetWeaponHolder(ulong.MaxValue);

        if (playerNetworkObject != null)
        {
            Vector3 dropPos = playerNetworkObject.transform.position +
                              playerNetworkObject.transform.forward * 1.4f +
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

        ConfirmDropRpc(weaponNetworkObject.NetworkObjectId, RpcTarget.Single(senderID, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void ConfirmDropRpc(ulong weaponNetworkObjectId, RpcParams rpcParams = default)
    {
        if (currentWeaponNetworkObject != null && currentWeaponNetworkObject.NetworkObjectId == weaponNetworkObjectId)
        {
            currentWeapon = null;
            currentWeaponScript = null;
            currentWeaponNetworkObject = null;
            isHoldingWeapon = false;

            if (reloadAnimCoroutine != null)
            {
                StopCoroutine(reloadAnimCoroutine);
                reloadAnimCoroutine = null;
            }

            weaponAnimation.SetBool(ISHoldingWeaponHash, false);
            weaponAnimation.SetBool(ISShootingHash, false);
            weaponAnimation.SetBool(ISReloadingHash, false);

            WeaponHUDManager.Instance?.ClearEquippedWeapon();
            Debug.Log("Drop confirmed for owner.");
        }
    }

    // =========================================================
    // SHOOT & RELOAD REQUESTS
    // =========================================================

    [Rpc(SendTo.Server)]
    private void RequestShootRpc(ulong weaponNetworkObjectId, Vector3 aimPoint, RpcParams rpcParams = default)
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
        weaponScript.Shoot(aimPoint);
    }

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