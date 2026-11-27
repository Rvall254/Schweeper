using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Schweeper.Visual
{
    /// <summary>
    /// Menyebar sampah luar angkasa melayang (3-layer depth parallax) khusus di Main Menu:
    /// - Layer 1: Sabuk sampah mengorbit tata surya (midground)
    /// - Layer 2: Sampah dekat kamera tepat di sebelah menu (foreground, tajam terfokus)
    /// - Layer 3: Serpihan mikro latar belakang
    /// Dilengkapi Depth of Field (Gaussian blur halus) di latar belakang agar sampah depan terfokus.
    /// </summary>
    public class MainMenuDebrisField : MonoBehaviour
    {
        [Header("Aset Sampah (Opsional: isi debrisPrefabs untuk model custom)")]
        public GameObject[] debrisPrefabs;
        public Mesh[] fallbackMeshes;
        public Material[] trashMaterials;

        [Header("Layer 1: Sabuk Sampah Mengorbit (Midground)")]
        public int orbitalCount = 26;
        public Vector2 orbitalRadiusRange = new Vector2(14f, 62f);
        public Vector2 orbitalHeightRange = new Vector2(-4.5f, 4.5f);
        public Vector2 orbitalSpeedDegRange = new Vector2(2.0f, 6.0f);
        public Vector2 orbitalScaleRange = new Vector2(0.55f, 1.35f);

        [Header("Layer 2: Sampah Dekat Kamera — Tepat di Sebelah Menu")]
        public int foregroundCount = 8;
        [Tooltip("Posisi horizontal di layar (0 = kiri, 1 = kanan). 0.34..0.58 = tepat di sebelah kanan tombol menu.")]
        public Vector2 fgViewportX = new Vector2(0.34f, 0.58f);
        [Tooltip("Posisi vertikal di layar (0 = bawah, 1 = atas).")]
        public Vector2 fgViewportY = new Vector2(0.16f, 0.84f);
        [Tooltip("Jarak dari kamera (makin kecil = makin dekat & tajam terfokus).")]
        public Vector2 fgDistanceRange = new Vector2(12f, 24f);
        public Vector2 fgCloseScaleRange = new Vector2(0.55f, 1.05f);
        public Vector2 fgViewportDriftSpeed = new Vector2(0.012f, 0.032f);

        [Header("Layer 3: Serpihan Mikro Latar (Background)")]
        public int backgroundCount = 10;
        public Vector2 bgRadiusRange = new Vector2(35f, 92f);
        public Vector2 bgHeightRange = new Vector2(-28f, -10f);
        public Vector2 bgScaleRange = new Vector2(0.45f, 0.85f);

        [Header("Background Blur (Depth of Field — Fokus ke Sampah Depan)")]
        public bool enableBackgroundBlur = true;
        [Tooltip("Jarak mulai blur (set > fgDistanceRange.y agar sampah depan tetap 100% tajam).")]
        public float blurStartDistance = 32f;
        [Tooltip("Jarak blur maksimal (area tata surya di ~110..150 unit).")]
        public float blurEndDistance = 135f;
        [Range(0.1f, 1.5f)]
        [Tooltip("Kekuatan blur latar belakang (0.55 = halus, tata surya tetap terbaca).")]
        public float blurMaxRadius = 0.55f;

        [Header("Umum")]
        public int seed = 2026;
        public Vector2 tumbleSpeedRange = new Vector2(8f, 26f);

        struct OrbitalItem
        {
            public Transform tr;
            public float radius;
            public float angleRad;
            public float angularSpeedRad;
            public float baseY;
            public float bobAmp;
            public float bobFreq;
            public float bobPhase;
            public Vector3 spinAxis;
            public float spinSpeed;
        }

        struct ForegroundItem
        {
            public Transform tr;
            public float vx;
            public float vy;
            public float depth;
            public Vector2 driftVel;
            public float bobAmp;
            public float bobFreq;
            public float bobPhase;
            public Vector3 spinAxis;
            public float spinSpeed;
        }

        readonly List<OrbitalItem> orbitals = new List<OrbitalItem>();
        readonly List<ForegroundItem> foregrounds = new List<ForegroundItem>();

        Camera cam;
        Mesh cubeMesh, cylinderMesh, capsuleMesh;
        Volume runtimeVolume;
        VolumeProfile runtimeProfile;
        DepthOfField runtimeDof;

        void Start()
        {
            cam = Camera.main;
            CachePrimitiveMeshes();
            SetupBackgroundBlur();

            var rng = new System.Random(seed);

            // Layer 1: Midground Orbital Junk Belt
            for (int i = 0; i < orbitalCount; i++)
            {
                float radius = Rand(rng, orbitalRadiusRange.x, orbitalRadiusRange.y);
                float angle = Rand(rng, 0f, Mathf.PI * 2f);
                float baseY = Rand(rng, orbitalHeightRange.x, orbitalHeightRange.y);
                float scale = Rand(rng, orbitalScaleRange.x, orbitalScaleRange.y);

                Transform tr = SpawnPiece(rng, "OrbitalTrash_" + i, scale, isScrapProp: true);
                tr.localPosition = new Vector3(Mathf.Cos(angle) * radius, baseY, Mathf.Sin(angle) * radius);

                float normR = Mathf.InverseLerp(orbitalRadiusRange.x, orbitalRadiusRange.y, radius);
                float degPerSec = Mathf.Lerp(orbitalSpeedDegRange.y, orbitalSpeedDegRange.x, normR);

                orbitals.Add(new OrbitalItem
                {
                    tr = tr,
                    radius = radius,
                    angleRad = angle,
                    angularSpeedRad = degPerSec * Mathf.Deg2Rad,
                    baseY = baseY,
                    bobAmp = Rand(rng, 0.35f, 1.1f),
                    bobFreq = Rand(rng, 0.35f, 0.85f),
                    bobPhase = Rand(rng, 0f, Mathf.PI * 2f),
                    spinAxis = RandUnitVector(rng),
                    spinSpeed = Rand(rng, tumbleSpeedRange.x, tumbleSpeedRange.y)
                });
            }

            // Layer 2: Foreground Sampah Dekat Kamera — Tepat di Sebelah Menu (Viewport-relative)
            for (int i = 0; i < foregroundCount; i++)
            {
                // Sebar merata secara vertikal agar tidak menumpuk di satu titik
                float slice = (i + Rand(rng, 0.15f, 0.85f)) / Mathf.Max(1, foregroundCount);
                float vy = Mathf.Lerp(fgViewportY.x, fgViewportY.y, slice);
                float vx = Rand(rng, fgViewportX.x, fgViewportX.y);
                float depth = Rand(rng, fgDistanceRange.x, fgDistanceRange.y);
                float scale = Rand(rng, fgCloseScaleRange.x, fgCloseScaleRange.y);

                Transform tr = SpawnPiece(rng, "FgTrash_" + i, scale, isScrapProp: true);
                if (cam) tr.position = cam.ViewportToWorldPoint(new Vector3(vx, vy, depth));

                float spd = Rand(rng, fgViewportDriftSpeed.x, fgViewportDriftSpeed.y);
                float dirAng = Rand(rng, 0f, Mathf.PI * 2f);

                foregrounds.Add(new ForegroundItem
                {
                    tr = tr,
                    vx = vx,
                    vy = vy,
                    depth = depth,
                    driftVel = new Vector2(Mathf.Cos(dirAng) * spd * 0.45f, Mathf.Sin(dirAng) * spd),
                    bobAmp = Rand(rng, 0.008f, 0.02f),
                    bobFreq = Rand(rng, 0.4f, 0.9f),
                    bobPhase = Rand(rng, 0f, Mathf.PI * 2f),
                    spinAxis = RandUnitVector(rng),
                    spinSpeed = Rand(rng, tumbleSpeedRange.x * 0.7f, tumbleSpeedRange.y * 0.85f)
                });
            }

            // Layer 3: Background Micro-Junk
            for (int i = 0; i < backgroundCount; i++)
            {
                float radius = Rand(rng, bgRadiusRange.x, bgRadiusRange.y);
                float angle = Rand(rng, 0f, Mathf.PI * 2f);
                float baseY = Rand(rng, bgHeightRange.x, bgHeightRange.y);
                float scale = Rand(rng, bgScaleRange.x, bgScaleRange.y);

                Transform tr = SpawnPiece(rng, "BgTrash_" + i, scale, isScrapProp: false);
                tr.localPosition = new Vector3(Mathf.Cos(angle) * radius, baseY, Mathf.Sin(angle) * radius);

                orbitals.Add(new OrbitalItem
                {
                    tr = tr,
                    radius = radius,
                    angleRad = angle,
                    angularSpeedRad = Rand(rng, 0.6f, 1.8f) * Mathf.Deg2Rad,
                    baseY = baseY,
                    bobAmp = Rand(rng, 0.4f, 1.0f),
                    bobFreq = Rand(rng, 0.2f, 0.5f),
                    bobPhase = Rand(rng, 0f, Mathf.PI * 2f),
                    spinAxis = RandUnitVector(rng),
                    spinSpeed = Rand(rng, tumbleSpeedRange.x * 0.5f, tumbleSpeedRange.y * 0.7f)
                });
            }
        }

        void SetupBackgroundBlur()
        {
            if (!enableBackgroundBlur) return;

            if (cam)
            {
                var camData = cam.GetUniversalAdditionalCameraData();
                if (camData) camData.renderPostProcessing = true;
            }

            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeDof = runtimeProfile.Add<DepthOfField>(overrides: true);
            runtimeDof.mode.Override(DepthOfFieldMode.Gaussian);
            runtimeDof.gaussianStart.Override(blurStartDistance);
            runtimeDof.gaussianEnd.Override(blurEndDistance);
            runtimeDof.gaussianMaxRadius.Override(blurMaxRadius);
            runtimeDof.highQualitySampling.Override(true);

            var volGo = new GameObject("MainMenu_BackgroundBlurVolume");
            volGo.transform.SetParent(transform, false);
            runtimeVolume = volGo.AddComponent<Volume>();
            runtimeVolume.isGlobal = true;
            runtimeVolume.priority = 20f;
            runtimeVolume.sharedProfile = runtimeProfile;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            // Sinkronkan blur live dari Inspector
            if (runtimeDof != null)
            {
                runtimeDof.active = enableBackgroundBlur;
                runtimeDof.gaussianStart.value = blurStartDistance;
                runtimeDof.gaussianEnd.value = blurEndDistance;
                runtimeDof.gaussianMaxRadius.value = blurMaxRadius;
            }

            for (int i = 0; i < orbitals.Count; i++)
            {
                OrbitalItem item = orbitals[i];
                if (!item.tr) continue;

                item.angleRad += item.angularSpeedRad * dt;
                float y = item.baseY + Mathf.Sin(t * item.bobFreq + item.bobPhase) * item.bobAmp;
                item.tr.localPosition = new Vector3(Mathf.Cos(item.angleRad) * item.radius, y, Mathf.Sin(item.angleRad) * item.radius);
                item.tr.Rotate(item.spinAxis, item.spinSpeed * dt, Space.World);
                orbitals[i] = item;
            }

            if (!cam) cam = Camera.main;
            if (!cam) return;

            // Update sampah foreground setelah kamera selesai bergerak di MainMenuController.Update()
            for (int i = 0; i < foregrounds.Count; i++)
            {
                ForegroundItem item = foregrounds[i];
                if (!item.tr) continue;

                item.vx += item.driftVel.x * dt;
                item.vy += item.driftVel.y * dt;

                // Pantulkan halus di dalam zona sebelah menu agar selalu di area fokus
                if (item.vx < fgViewportX.x) { item.vx = fgViewportX.x; item.driftVel.x = Mathf.Abs(item.driftVel.x); }
                else if (item.vx > fgViewportX.y) { item.vx = fgViewportX.y; item.driftVel.x = -Mathf.Abs(item.driftVel.x); }

                if (item.vy < fgViewportY.x) { item.vy = fgViewportY.x; item.driftVel.y = Mathf.Abs(item.driftVel.y); }
                else if (item.vy > fgViewportY.y) { item.vy = fgViewportY.y; item.driftVel.y = -Mathf.Abs(item.driftVel.y); }

                float bobY = Mathf.Sin(t * item.bobFreq + item.bobPhase) * item.bobAmp;
                item.tr.position = cam.ViewportToWorldPoint(new Vector3(item.vx, item.vy + bobY, item.depth));
                item.tr.Rotate(item.spinAxis, item.spinSpeed * dt, Space.World);
                foregrounds[i] = item;
            }
        }

        void OnDestroy()
        {
            if (runtimeProfile != null)
            {
                Destroy(runtimeProfile);
                runtimeProfile = null;
            }
        }

        Transform SpawnPiece(System.Random rng, string pieceName, float baseScale, bool isScrapProp)
        {
            if (debrisPrefabs != null && debrisPrefabs.Length > 0)
            {
                var prefab = debrisPrefabs[rng.Next(debrisPrefabs.Length)];
                if (prefab != null)
                {
                    var inst = Instantiate(prefab, transform);
                    inst.name = pieceName;
                    inst.transform.localScale = Vector3.one * baseScale;
                    inst.transform.localRotation = Quaternion.Euler(Rand(rng, 0f, 360f), Rand(rng, 0f, 360f), Rand(rng, 0f, 360f));
                    foreach (var col in inst.GetComponentsInChildren<Collider>()) Destroy(col);
                    return inst.transform;
                }
            }

            var go = new GameObject(pieceName);
            go.transform.SetParent(transform, false);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            int shapeKind = rng.Next(4);
            if (shapeKind == 0)
            {
                mf.sharedMesh = cubeMesh;
                go.transform.localScale = isScrapProp
                    ? new Vector3(baseScale * Rand(rng, 1.1f, 1.8f), baseScale * Rand(rng, 0.15f, 0.35f), baseScale * Rand(rng, 0.7f, 1.3f))
                    : Vector3.one * baseScale;
            }
            else if (shapeKind == 1)
            {
                mf.sharedMesh = cylinderMesh;
                go.transform.localScale = new Vector3(baseScale * 0.65f, baseScale * Rand(rng, 0.5f, 1.0f), baseScale * 0.65f);
            }
            else if (shapeKind == 2)
            {
                mf.sharedMesh = capsuleMesh;
                go.transform.localScale = new Vector3(baseScale * 0.45f, baseScale * Rand(rng, 0.7f, 1.2f), baseScale * 0.45f);
            }
            else
            {
                mf.sharedMesh = (fallbackMeshes != null && fallbackMeshes.Length > 0)
                    ? fallbackMeshes[rng.Next(fallbackMeshes.Length)]
                    : cubeMesh;
                go.transform.localScale = new Vector3(
                    baseScale * Rand(rng, 0.6f, 1.0f),
                    baseScale * Rand(rng, 0.5f, 0.9f),
                    baseScale * Rand(rng, 0.6f, 1.0f));
            }

            if (trashMaterials != null && trashMaterials.Length > 0)
                mr.sharedMaterial = trashMaterials[rng.Next(trashMaterials.Length)];

            go.transform.localRotation = Quaternion.Euler(Rand(rng, 0f, 360f), Rand(rng, 0f, 360f), Rand(rng, 0f, 360f));
            return go.transform;
        }

        void CachePrimitiveMeshes()
        {
            cubeMesh = GetPrimitiveMesh(PrimitiveType.Cube);
            cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            capsuleMesh = GetPrimitiveMesh(PrimitiveType.Capsule);
        }

        static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            var tmp = GameObject.CreatePrimitive(type);
            Mesh m = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return m;
        }

        static float Rand(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        static Vector3 RandUnitVector(System.Random rng)
        {
            Vector3 v = new Vector3(Rand(rng, -1f, 1f), Rand(rng, -1f, 1f), Rand(rng, -1f, 1f));
            return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.up;
        }
    }
}
