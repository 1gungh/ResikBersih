using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RandomSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public float spawnDelay = 0.1f;

    private bool hasSpawned = false;

    private void Awake()
    {
        // Sembunyikan semua children (sampah) di awal
        foreach (Transform child in transform)
            child.gameObject.SetActive(false);
    }

    public void SpawnObjects()
    {
        if (hasSpawned) return;
        StartCoroutine(RevealTrash());
    }

    private IEnumerator RevealTrash()
    {
        hasSpawned = true;
        int count = 0;

        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(true);
            count++;
            yield return new WaitForSeconds(spawnDelay);
        }

        Debug.Log($"[RandomSpawner] {count} sampah muncul!");

        QuestManager questManager = FindFirstObjectByType<QuestManager>();
        if (questManager != null)
            questManager.StartQuest(count);
    }
}