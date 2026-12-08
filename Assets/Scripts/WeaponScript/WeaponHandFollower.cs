using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class WeaponHandFollower : NetworkBehaviour
{
    [Header("Hand Alignment Offsets (Meters / Degrees)")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    [SerializeField] private Vector3 rotationOffset = Vector3.zero;

    [Header("Play Mode Alignment Tool")]
    [Tooltip("Check this in Play Mode while holding the weapon to move and rotate it freely in the Scene view.")]
    [SerializeField] private bool calibrateInPlayMode = false;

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

            if (weaponRb != null)
                weaponRb.isKinematic = !IsServer;

            SetCollidersEnabled(true);
        }
    }

    private void LateUpdate()
    {
        if (targetHolder == null || calibrateInPlayMode)
            return;

        SnapToHolder();
    }

    private void SnapToHolder()
    {
        transform.position = targetHolder.position + targetHolder.rotation * positionOffset;
        transform.rotation = targetHolder.rotation * Quaternion.Euler(rotationOffset);
    }

    [ContextMenu("Capture Offset From Current Transform")]
    private void CaptureOffsetFromCurrentTransform()
    {
        if (targetHolder == null)
        {
            Debug.LogWarning("WeaponHandFollower: Pick up the weapon in Play Mode before capturing the offset.");
            return;
        }

        positionOffset = Quaternion.Inverse(targetHolder.rotation) * (transform.position - targetHolder.position);
        rotationOffset = (Quaternion.Inverse(targetHolder.rotation) * transform.rotation).eulerAngles;
        calibrateInPlayMode = false;

        Debug.Log($"CAPTURED OFFSET for {name} | Pos: {positionOffset} | Rot: {rotationOffset}");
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