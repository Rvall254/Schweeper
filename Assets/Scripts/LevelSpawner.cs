using System.Collections.Generic;
using UnityEngine;

/// <summary>Menyebar tumpukan sampah & asteroid sesuai data planet (GameFlow.Level).</summary>
public class LevelSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public DebrisCluster[] clusterPrefabs;
    public Asteroid[] asteroidPrefabs;

    [Header("Penempatan")]
    public float safeRadiusAroundStart = 14f;
    public float minClusterSpacing = 12f;
    public float minAsteroidSpacing = 6f;
    public int seed = 0;                     // 0 = acak tiap main

    void Start()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        PlanetData cfg = gm.Level;

        // Boss fight: tanpa tumpukan sampah, meteor dibuat sedikit agar pemain bisa menghindari terjangan
        int clusterCount = cfg.clusterCount;
        int asteroidCount = cfg.asteroidCount;
        if (GameFlow.BossFightActive)
        {
            clusterCount = 0;
            var bm = BossFightManager.Instance;
            asteroidCount = bm != null ? bm.asteroidCount : 6;
        }

        if (seed != 0) Random.InitState(seed);
        float R = gm.playAreaRadius * 0.9f;
        var placedClusters = new List<Vector3>();
        var placedAsteroids = new List<Vector3>();

        for (int i = 0; i < clusterCount && clusterPrefabs.Length > 0; i++)
        {
            Vector3 p = Vector3.zero;
            if (gm.IsTutorial && i == 0)
            {
                p = new Vector3(0f, 0f, 38f);        // cluster pertama di depan kapal, agar mudah ditemukan
            }
            else
            {
                bool found = false;
                for (int tries = 0; tries < 40; tries++)
                {
                    Vector2 r = Random.insideUnitCircle * R;
                    Vector3 candidate = new Vector3(r.x, 0f, r.y);
                    if (candidate.magnitude < safeRadiusAroundStart) continue;
                    bool ok = true;
                    foreach (var q in placedClusters) if ((q - candidate).magnitude < minClusterSpacing) { ok = false; break; }
                    if (ok) { p = candidate; found = true; break; }
                }
                if (!found)
                {
                    float ang = (i / (float)Mathf.Max(1, clusterCount)) * Mathf.PI * 2f;
                    float dist = Mathf.Lerp(safeRadiusAroundStart + 4f, R, 0.65f);
                    p = new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                }
            }
            placedClusters.Add(p);
            var prefab = clusterPrefabs[Random.Range(0, clusterPrefabs.Length)];
            var c = Instantiate(prefab, p, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            c.Setup(Random.Range(cfg.trashRange.x, cfg.trashRange.y + 1));
        }

        for (int i = 0; i < asteroidCount && asteroidPrefabs.Length > 0; i++)
        {
            Vector3 p = Vector3.zero;
            bool found = false;
            for (int tries = 0; tries < 30; tries++)
            {
                Vector2 r = Random.insideUnitCircle * R;
                Vector3 candidate = new Vector3(r.x, 0f, r.y);
                if (candidate.magnitude < safeRadiusAroundStart)
                {
                    Vector2 dir = r.sqrMagnitude > 0.0001f ? r.normalized : Vector2.right;
                    candidate = new Vector3(dir.x, 0f, dir.y) * safeRadiusAroundStart;
                }
                bool ok = true;
                foreach (var q in placedClusters) if ((q - candidate).magnitude < minAsteroidSpacing) { ok = false; break; }
                if (ok) foreach (var q in placedAsteroids) if ((q - candidate).magnitude < minAsteroidSpacing) { ok = false; break; }
                if (ok) { p = candidate; found = true; break; }
            }
            if (!found)
            {
                float ang = (i / (float)Mathf.Max(1, asteroidCount)) * Mathf.PI * 2f + 0.5f;
                p = new Vector3(Mathf.Cos(ang) * (safeRadiusAroundStart + 6f), 0f, Mathf.Sin(ang) * (safeRadiusAroundStart + 6f));
            }
            placedAsteroids.Add(p);
            var prefab = asteroidPrefabs[Random.Range(0, asteroidPrefabs.Length)];
            Instantiate(prefab, p, Random.rotation);
        }
    }
}
