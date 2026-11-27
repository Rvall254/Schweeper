using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Schweeper.UI;

/// <summary>
/// Otomatis memasang Radio.mp4 sebagai looping transparent icon di dalam kotak kanan bawah (UIKit_IllusFrame)
/// pada scene Story tanpa mengubah objek lain.
/// </summary>
[InitializeOnLoad]
public static class StoryRadioVideoInstaller
{
    const string StoryScenePath = "Assets/Schweeper/Scenes/Story.unity";
    const string TargetBoxName  = "UIKit_IllusFrame";
    const string VideoPath      = "Assets/Schweeper/Video/Radio.mp4";
    const string ShaderPath     = "Assets/Schweeper/Shaders/UIVideoTransparentKey.shader";

    static string AutoKey => "Schweeper_StoryRadioVideoInstalled_20261126_" + Application.dataPath;

    static StoryRadioVideoInstaller()
    {
        if (EditorPrefs.GetBool(AutoKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (InstallIntoStoryScene(silent: true))
                EditorPrefs.SetBool(AutoKey, true);
        };
    }

    [MenuItem("Schweeper/Pasang Video Radio ke Story (Kotak Kanan Bawah)", false, 50)]
    public static void InstallFromMenu()
    {
        if (InstallIntoStoryScene(silent: false))
            EditorPrefs.SetBool(AutoKey, true);
    }

    [MenuItem("Schweeper/Pasang Video Radio ke Objek Terpilih", false, 51)]
    public static void AttachToSelected()
    {
        GameObject target = Selection.activeGameObject;
        if (target == null || target.GetComponent<RectTransform>() == null)
        {
            EditorUtility.DisplayDialog("Pasang Video Radio",
                "Pilih dulu GameObject kotak UI di Hierarchy, lalu jalankan menu ini lagi.", "OK");
            return;
        }
        AttachToTarget(target, silent: false);
    }

    static bool InstallIntoStoryScene(bool silent)
    {
        VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
        if (clip == null)
        {
            if (!silent) Debug.LogError("[StoryRadioVideoInstaller] Video tidak ditemukan di: " + VideoPath);
            return false;
        }

        Scene active = SceneManager.GetActiveScene();
        bool alreadyOpen = active.path == StoryScenePath;
        Scene storyScene = alreadyOpen ? active : EditorSceneManager.OpenScene(StoryScenePath, OpenSceneMode.Single);

        GameObject box = null;
        foreach (var root in storyScene.GetRootGameObjects())
        {
            var found = FindRecursive(root.transform, TargetBoxName);
            if (found != null) { box = found.gameObject; break; }
        }

        if (box == null)
        {
            if (!silent) Debug.LogError("[StoryRadioVideoInstaller] GameObject " + TargetBoxName + " tidak ditemukan di Story.unity");
            return false;
        }

        AttachToTarget(box, silent);
        EditorSceneManager.SaveScene(storyScene);

        if (!alreadyOpen && !string.IsNullOrEmpty(active.path) && System.IO.File.Exists(active.path))
            EditorSceneManager.OpenScene(active.path, OpenSceneMode.Single);

        return true;
    }

    static void AttachToTarget(GameObject target, bool silent)
    {
        VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (clip == null) return;

        Transform existing = target.transform.Find("RadioVideoIcon");
        GameObject go = existing ? existing.gameObject : new GameObject("RadioVideoIcon", typeof(RectTransform));
        if (!existing) go.transform.SetParent(target.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(14f, 14f);
        rt.offsetMax = new Vector2(-14f, -14f);
        rt.localScale = Vector3.one;

        var raw = go.GetComponent<RawImage>() ?? go.AddComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;

        var vp = go.GetComponent<VideoPlayer>() ?? go.AddComponent<VideoPlayer>();
        vp.clip = clip;
        vp.playOnAwake = true;
        vp.isLooping = true;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.audioOutputMode = VideoAudioOutputMode.None;

        var icon = go.GetComponent<LoopingVideoIcon>() ?? go.AddComponent<LoopingVideoIcon>();
        icon.videoClip = clip;
        icon.muteAudio = true;
        icon.transparentKeyShader = shader;
        icon.keyCutoff = 0.018f;
        icon.keySmoothness = 0.035f;
        icon.iconZoom = 2.0f;

        var fitter = go.GetComponent<AspectRatioFitter>() ?? go.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (clip.height > 0) fitter.aspectRatio = (float)clip.width / clip.height;

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(target.scene);
        if (!silent) Selection.activeGameObject = go;
        Debug.Log("[StoryRadioVideoInstaller] Radio.mp4 (transparan looping) terpasang di " + target.name);
    }

    static Transform FindRecursive(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindRecursive(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }
}
