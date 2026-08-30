using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GAME 1303 — reuse objects instead of creating and destroying them. (Ex 9)
///
/// WHY IT EXISTS
///   Instantiate and Destroy are expensive. A bullet-hell that spawns 500 bullets a
///   second will stutter on a lab machine. A pool creates them once and recycles
///   them, which turns a stuttering game into a smooth one for no design cost.
///
/// SETUP
///   Add to any GameObject, assign a prefab, set initialSize. Then call Get() and
///   Return(obj) instead of Instantiate and Destroy. Spawner does this for you.
///
/// You are not expected to write this. You are expected to know when to reach for it:
/// anything that spawns more than about ten of something per second.
/// </summary>
[AddComponentMenu("GAME 1303/Progression/Object Pool")]
public class ObjectPool : MonoBehaviour
{
    [Header("Pool")]
    public GameObject prefab;

    [Tooltip("How many to create up front. Aim for the most you will ever need at once.")]
    public int initialSize = 20;

    [Tooltip("Create extras if the pool runs dry. Turning this OFF caps the count, which is sometimes what you want.")]
    public bool expandable = true;

    readonly Queue<GameObject> _available = new Queue<GameObject>();
    readonly List<GameObject> _all = new List<GameObject>();

    public int TotalCount => _all.Count;
    public int AvailableCount => _available.Count;

    void Awake()
    {
        for (int i = 0; i < initialSize; i++) CreateOne();
    }

    GameObject CreateOne()
    {
        if (prefab == null)
        {
            Debug.LogError("[ObjectPool] No prefab assigned.", this);
            return null;
        }

        GameObject go = Instantiate(prefab, transform);
        go.SetActive(false);
        _available.Enqueue(go);
        _all.Add(go);
        return go;
    }

    /// <summary>Take one out of the pool. Returns null if empty and not expandable.</summary>
    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        if (_available.Count == 0)
        {
            if (!expandable) return null;
            CreateOne();
        }

        GameObject go = _available.Dequeue();
        go.transform.SetPositionAndRotation(position, rotation);
        go.SetActive(true);
        return go;
    }

    /// <summary>Put one back. ALWAYS call this instead of Destroy on a pooled object.</summary>
    public void Return(GameObject go)
    {
        if (go == null) return;
        go.SetActive(false);
        go.transform.SetParent(transform);
        if (!_available.Contains(go)) _available.Enqueue(go);
    }

    /// <summary>Deactivate everything — useful on restart.</summary>
    public void ReturnAll()
    {
        foreach (var go in _all) Return(go);
    }
}
