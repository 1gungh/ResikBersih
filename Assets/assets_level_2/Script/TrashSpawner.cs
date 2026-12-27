using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Activates level trash collectibles upon quest start, normalizes tags/colliders,
/// attaches subtle floating motion, and initializes QuestManager with an accurate count.
/// </summary>
public class TrashSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public float spawnDelay = 0.04f;

    private bool hasSpawned;

    private void Awake()
    {
        foreach (Transform child in transform)
            child.gameObject.SetActive(false);
    }

    public void SpawnObjects()
    {
        if (hasSpawned) return;
        StartCoroutine(RevealTrashRoutine());
    }

    private IEnumerator RevealTrashRoutine()
    {
        hasSpawned = true;
        int spawnedCount = 0;

        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(true);
            NormalizeTrashObject(child.gameObject);

            if (child.GetComponent<FloatingBob>() == null)
            {
                FloatingBob bob = child.gameObject.AddComponent<FloatingBob>();
                bob.amplitude = 0.06f;
                bob.frequency = 2.4f;
            }

            spawnedCount++;
            if (spawnDelay > 0f)
                yield return new WaitForSeconds(spawnDelay);
        }

        int totalSceneTrash = CountAndNormalizeAllSceneTrash();
        int finalCount = Mathf.Max(spawnedCount, totalSceneTrash);

        QuestManager questManager = FindFirstObjectByType<QuestManager>();
        if (questManager != null)
            questManager.StartQuest(finalCount);
    }

    public static void NormalizeTrashObject(GameObject go)
    {
        if (go == null) return;
        if (go.CompareTag("Trash") || (go.CompareTag("Untagged") && go.GetComponent<Collider2D>() != null))
            go.tag = "trash";

        Collider2D col = go.GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    public static int CountAndNormalizeAllSceneTrash()
    {
        HashSet<GameObject> unique = new HashSet<GameObject>();
        CollectTaggedTrash("trash", unique, normalizeTag: false);
        CollectTaggedTrash("Trash", unique, normalizeTag: true);
        return unique.Count;
    }

    private static void CollectTaggedTrash(string tagName, HashSet<GameObject> accumulator, bool normalizeTag)
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(tagName))
        {
            if (go.GetComponent<TrashSpawner>() != null || go.GetComponent<Collider2D>() == null)
                continue;

            if (normalizeTag) go.tag = "trash";
            accumulator.Add(go);
        }
    }
}
