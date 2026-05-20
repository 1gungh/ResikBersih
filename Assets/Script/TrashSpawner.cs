using UnityEngine;

public class TrashSpawner : MonoBehaviour
{
    public GameObject trashPrefab;
    public GameObject spawnEffect;

    public void SpawnTrash()
    {
        Instantiate(spawnEffect, transform.position, Quaternion.identity);

        Instantiate(trashPrefab, transform.position, Quaternion.identity);
    }
}