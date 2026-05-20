using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public int sampahTerkumpul = 0;
    public int targetSampah = 8;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("trash"))
        {
            sampahTerkumpul++;

            Debug.Log("Sampah terkumpul: " + sampahTerkumpul + "/" + targetSampah);

            Destroy(other.gameObject);

            if (sampahTerkumpul >= targetSampah)
            {
                Debug.Log("QUEST SELESAI! YOU WIN!");
                Time.timeScale = 0f;
            }
        }
    }
}