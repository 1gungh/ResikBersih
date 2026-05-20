using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RandomSpawner : MonoBehaviour
{
    public GameObject itemPrefab;

    public int jumlahSpawn = 10;
    public float radius = 5f;

    public void SpawnObjects()
    {
        for (int i = 0; i < jumlahSpawn; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * radius;

            Vector3 randomPos = transform.position +
                new Vector3(randomCircle.x, randomCircle.y, 0);

            Instantiate(itemPrefab, randomPos, Quaternion.identity);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(transform.position, radius);
    }
}