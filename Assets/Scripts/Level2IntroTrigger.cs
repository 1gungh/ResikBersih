using System.Collections;
using UnityEngine;

/// <summary>
/// Plays the Ambulance arrival chime and intro notification when entering Level 2.
/// </summary>
public class Level2IntroTrigger : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(0.4f);

        GameAudioManager.Instance?.PlayAmbulanceSiren();
        GameHUD.Instance?.ShowToast("Ambulans berhasil masuk! Temui Warga [E] untuk membersihkan jalur menuju Raja Sampah!", 4.2f);
    }
}
