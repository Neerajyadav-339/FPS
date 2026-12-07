using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class WeaponHandFollower : NetworkBehaviour
{
    [Header("Hand Alignment Offsets (Meters / Degrees)")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    [SerializeField] private Vector3 rotationOffset = Vector3.zero;

    private Transform targetHolder;
    private NetworkTransform networkTransform;
    private Rigidbody weaponRb;
    private Collider[] weaponColliders;

    private void Awake()
    {
        networkTransform = GetComponent<NetworkTransform>();
        weaponRb = GetComponent<Rigidbody>();
        weaponColliders = GetComponentsInChildren<Collider>(true);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        BindToParent(transform.parent);
    }

    public override void OnNetworkObjectParentChanged(NetworkObject parentNetworkObject)
    {
        base.OnNetworkObjectParentChanged(parentNetworkObject);
        BindToParent(parentNetworkObject != null ? parentNetworkObject.transform : null);
    }

    private void BindToParent(Transform parentTransform)
    {
        if (parentTransform != null)
        {
            PlayerWeaponContraroll weaponController = parentTransform.GetComponent<PlayerWeaponContraroll>();
            targetHolder = weaponController != null ? weaponController.GetWeaponHolder() : parentTransform;

            // Stop NetworkTransform and local physics/colliders on ALL clients while held
            if (networkTransform != null)
                networkTransform.enabled = false;

            if (weaponRb != null)
                weaponRb.isKinematic = true;

            SetCollidersEnabled(false);
            SnapToHolder();
        }
        else
        {
            targetHolder = null;

            if (networkTransform != null)
                networkTransform.enabled = true;

            // Only the server simulates dropped weapon gravity; NetworkTransform syncs it to clients
            if (weaponRb != null)
                weaponRb.isKinematic = !IsServer;

            SetCollidersEnabled(true);
        }
    }

    private void LateUpdate()
    {
        if (targetHolder == null)
            return;

        SnapToHolder();
    }

    private void SnapToHolder()
    {
        transform.position = targetHolder.position + targetHolder.rotation * positionOffset;
        transform.rotation = targetHolder.rotation * Quaternion.Euler(rotationOffset);
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        if (weaponColliders == null) return;

        foreach (Collider col in weaponColliders)
        {
            if (col != null)
                col.enabled = enabledState;
        }
    }
}