using UnityEngine;

/// <summary>Data satu planet/level. Ubah angka di PlanetDatabase untuk tuning level.</summary>
[System.Serializable]
public class PlanetData
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public bool playable = true;

    public int clusterCount = 6;
    public int asteroidCount = 15;
    public Vector2Int trashRange = new Vector2Int(15, 30);
    public float asteroidSpeedMul = 1f;
    public float parTime = 120f;
    public string difficultyLabel = "Sedang";

    public int EstimatedTrash { get { return (trashRange.x + trashRange.y) / 2 * clusterCount; } }
}

public static class PlanetDatabase
{
    public static readonly PlanetData[] All = new PlanetData[]
    {
        new PlanetData {
            id = "earth", displayName = "Bumi (Orbit Bumi)", difficultyLabel = "Mudah (Latihan)",
            description = "Rumah kita. Sampah menggunung di sekitar orbit dan atmosfer bawah. Mulailah dari sini dan pelajari semua kemampuan kapalmu.",
            clusterCount = 3, asteroidCount = 4, trashRange = new Vector2Int(12, 18), asteroidSpeedMul = 0.6f, parTime = 90f },

        new PlanetData {
            id = "moon", displayName = "Bulan", difficultyLabel = "Sedang",
            description = "Kawah-kawah Bulan menjadi tempat pembuangan favorit proyek Langit Bersih. Tumpukan limbah kargo berserakan di permukaannya.",
            clusterCount = 6, asteroidCount = 14, trashRange = new Vector2Int(15, 30), asteroidSpeedMul = 1.0f, parTime = 120f },

        new PlanetData {
            id = "mars", displayName = "Mars", difficultyLabel = "Sulit",
            description = "Koloni Mars tertimbun kontainer limbah dari Bumi. Rintangan yang lebih cepat membuat pembersihan jauh lebih berbahaya.",
            clusterCount = 8, asteroidCount = 25, trashRange = new Vector2Int(18, 36), asteroidSpeedMul = 1.3f, parTime = 160f },

        new PlanetData { id = "mercury", displayName = "Merkurius", playable = false, description = "Segera hadir." },
        new PlanetData { id = "venus",   displayName = "Venus",     playable = false, description = "Segera hadir." },
        new PlanetData { id = "jupiter", displayName = "Jupiter",   playable = false, description = "Segera hadir. Kabarnya ada sesuatu yang sangat besar di sana..." },
        new PlanetData { id = "saturn",  displayName = "Saturnus",  playable = false, description = "Segera hadir." },
        new PlanetData { id = "uranus",  displayName = "Uranus",    playable = false, description = "Segera hadir." },
        new PlanetData { id = "neptune", displayName = "Neptunus",  playable = false, description = "Segera hadir." },
    };

    public static PlanetData Get(string id)
    {
        foreach (var p in All) if (p.id == id) return p;
        return All[0];
    }

    public static bool Exists(string id)
    {
        foreach (var p in All) if (p.id == id) return true;
        return false;
    }

    public static bool IsUnlocked(PlanetData p)
    {
        if (p == null || !p.playable) return false;
        switch (p.id)
        {
            case "earth": return true;
            case "moon":  return GameProgress.TutorialDone || GameProgress.GetStars("earth") > 0;
            case "mars":  return GameProgress.GetStars("moon") > 0;
            default:      return false;
        }
    }

    public static string LockedReason(PlanetData p)
    {
        if (!p.playable) return "Segera hadir";
        if (p.id == "mars") return "Selesaikan Bulan dulu";
        return "Terkunci";
    }
}
