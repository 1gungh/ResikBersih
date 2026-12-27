using UnityEngine;

/// <summary>
/// Immutable chapter narrative metadata for cinematic pixel letterbox zone titles and boss intros.
/// </summary>
public readonly struct StoryChapterData
{
    public readonly string ChapterTag;
    public readonly string Title;
    public readonly string Synopsis;
    public readonly Color AccentColor;

    public StoryChapterData(string tag, string title, string synopsis, Color accent)
    {
        ChapterTag = tag;
        Title = title;
        Synopsis = synopsis;
        AccentColor = accent;
    }
}

/// <summary>
/// Central Indonesian lore database weaving MainMenu -> Kampung Melati -> Jalur Evakuasi -> Final Boss
/// into one cohesive eco-action narrative ("Operasi Resik Bersih").
/// </summary>
public static class StoryDatabase
{
    public static bool TryGetChapterIntro(string sceneName, out StoryChapterData data)
    {
        switch (sceneName)
        {
            case "Village (Level1)":
                data = new StoryChapterData(
                    "Bab I  -  Kampung Melati",
                    "DESA TERKEPUNG LIMBAH",
                    "Bersihkan sampah & monster Slime agar ambulans dapat masuk ke desa.",
                    PixelUIStyle.BrassGold
                );
                return true;

            case "Level2":
                data = new StoryChapterData(
                    "Bab II  -  Jembatan Kali Melati",
                    "KORIDOR EVAKUASI",
                    "Seberangi Jembatan Kali Melati dan bersihkan jalur menuju gerbang TPA!",
                    PixelUIStyle.MossBright
                );
                return true;

            case "FinalBoss":
                data = new StoryChapterData(
                    "Bab Akhir  -  Pusat TPA",
                    "TAHTA RAJA SAMPAH",
                    "Hadapi wujud puncak polusi agar ambulans warga dapat melintasi desa!",
                    PixelUIStyle.CrimsonBright
                );
                return true;

            default:
                data = default;
                return false;
        }
    }
}
