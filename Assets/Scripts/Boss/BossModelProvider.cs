using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mengambil model hiu (Sharkbot+Animation.fbx) beserta klip animasinya LANGSUNG dari file FBX, tanpa prefab dan tanpa menu Setup.
///
/// Di Editor : FBX dibaca langsung dari lokasi aslinya (EditorModelPath). Kalau file dipindah, dicari otomatis berdasarkan nama "Sharkbot".
/// Di Build  : salin/pindahkan FBX ke Assets/Resources/Boss/ (nama file tetap Sharkbot+Animation.fbx) agar ikut terbawa ke build.
///
/// Arah kepala: di Editor, tekan tombol Y saat boss fight untuk memutar model 90 derajat sampai kepala menghadap ke depan.
/// Nilainya diingat otomatis. Untuk build, isi DefaultYawOffset dengan angka yang tampil di Console.
/// </summary>
public static class BossModelProvider
{
    public const string EditorModelPath = "Assets/Schweeper/Prefabs/_fbx/Sharkbot+Animation.fbx";
    public const string ResourceName = "Boss/Sharkbot+Animation";
    public const float DefaultYawOffset = 0f;

    const string YawKey = "Schweeper_SharkYaw";
    const string UiKitFolder = "Assets/Schweeper/UI/UIKit/";

    static GameObject cachedModel;
    static AnimationClip[] cachedClips;

    /// <summary>True jika model FBX bisa dimuat.</summary>
    public static bool Available
    {
        get
        {
            GameObject m;
            AnimationClip[] c;
            return TryGet(out m, out c);
        }
    }

    public static bool TryGet(out GameObject model, out AnimationClip[] clips)
    {
        if (cachedModel != null)
        {
            model = cachedModel;
            clips = cachedClips;
            return true;
        }

        model = null;
        clips = new AnimationClip[0];

#if UNITY_EDITOR
        string path = EditorModelPath;
        model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null)
        {
            // file dipindah: cari berdasarkan nama
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("Sharkbot t:Model"))
            {
                string p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var m = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (m != null) { path = p; model = m; break; }
            }
        }
        if (model != null)
        {
            var list = new List<AnimationClip>();
            foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var c = o as AnimationClip;
                if (c != null && !c.name.StartsWith("__preview__")) list.Add(c);
            }
            clips = list.ToArray();
            cachedModel = model;
            cachedClips = clips;
            return true;
        }
#endif

        model = Resources.Load<GameObject>(ResourceName);
        if (model != null)
        {
            var list2 = new List<AnimationClip>();
            foreach (var c in Resources.LoadAll<AnimationClip>(ResourceName))
                if (c != null && !c.name.StartsWith("__preview__")) list2.Add(c);
            clips = list2.ToArray();
            cachedModel = model;
            cachedClips = clips;
            return true;
        }

        model = null;
        return false;
    }

    /// <summary>Putaran yaw (derajat) agar kepala hiu menghadap depan (+Z).</summary>
    public static float YawOffset
    {
        get
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorPrefs.HasKey(YawKey)) return UnityEditor.EditorPrefs.GetFloat(YawKey);
#endif
            return DefaultYawOffset;
        }
        set
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetFloat(YawKey, value);
#endif
        }
    }

    /// <summary>Sprite UI Kit (untuk bar nyawa boss). Null jika tidak ditemukan; UI memakai warna polos.</summary>
    public static Sprite LoadSprite(string fileNameWithoutExtension)
    {
#if UNITY_EDITOR
        var s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(UiKitFolder + fileNameWithoutExtension + ".png");
        if (s != null) return s;
#endif
        return Resources.Load<Sprite>("UIKit/" + fileNameWithoutExtension);
    }
}
