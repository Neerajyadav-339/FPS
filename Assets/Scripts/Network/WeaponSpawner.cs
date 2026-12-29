using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

[Serializable]
public class WeaponSpawnGroup
{
    public string label = "Weapon";
    public bool isEnabled = true;
    public GameObject weaponPrefab;
    public Transform[] spawnPoints;
}

public class WeaponSpawner : MonoBehaviour
{
    public static WeaponSpawner Instance { get; private set; }

    [Header("Weapon Spawn Groups (All Prefabs Must Be in DefaultNetworkPrefabs)")]
    [SerializeField] private List<WeaponSpawnGroup> weaponGroups = new List<WeaponSpawnGroup>();

    [Header("Ground Snap & Network Pacing")]
    [SerializeField] private float groundClearance = 0.25f;
    [SerializeField] private float raycastStartHeight = 10f;
    [SerializeField] private float maxRaycastDistance = 60f;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float delayBetweenSpawns = 0.05f;

    private bool hasSpawned;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SpawnAllWeapons()
    {
        if (hasSpawned) return;
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

        hasSpawned = true;
        StartCoroutine(SpawnAllWeaponsRoutine());
    }

    private IEnumerator SpawnAllWeaponsRoutine()
    {
        yield return new WaitForSeconds(0.15f);

        foreach (WeaponSpawnGroup group in weaponGroups)
        {
            if (group == null || !group.isEnabled) continue;
            yield return StartCoroutine(SpawnGroupRoutine(group.weaponPrefab, group.spawnPoints));
        }
    }

    private IEnumerator SpawnGroupRoutine(GameObject prefab, Transform[] points)
    {
        if (prefab == null || points == null) yield break;

        foreach (Transform pt in points)
        {
            if (pt == null) continue;

            Vector3 spawnPos = GetGroundedPosition(pt.position);
            GameObject instance = Instantiate(prefab, spawnPos, pt.rotation);

            if (instance.TryGetComponent(out Rigidbody rb))
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            NetworkObject netObj = instance.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                netObj.Spawn(destroyWithScene: true);
            }
            else
            {
                Debug.LogError($"WeaponSpawner: {prefab.name} is missing a NetworkObject component!");
                Destroy(instance);
            }

            if (delayBetweenSpawns > 0f)
            {
                yield return new WaitForSeconds(delayBetweenSpawns);
            }
        }
    }

    private Vector3 GetGroundedPosition(Vector3 rawPos)
    {
        Vector3 rayOrigin = rawPos + Vector3.up * raycastStartHeight;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, maxRaycastDistance, groundLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * groundClearance;
        }

        return rawPos + Vector3.up * groundClearance;
    }
}
