using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Otomatis menambahkan NeonOutlineRendererFeature ke PC_Renderer & Mobile_Renderer
/// sekali saat pertama kali di-import, serta menyediakan menu di Schweeper.
/// </summary>
[InitializeOnLoad]
public static class NeonOutlineSetup
{
    private const string ShaderPath = "Assets/Schweeper/Shaders/NeonOutline.shader";
    private static readonly string[] RendererPaths =
    {
        "Assets/Settings/PC_Renderer.asset",
        "Assets/Settings/Mobile_Renderer.asset"
    };

    private static string PrefKey => "Schweeper_NeonOutlineAutoInstalled_" + Application.dataPath;

    static NeonOutlineSetup()
    {
        if (EditorPrefs.GetBool(PrefKey, false))
            return;

        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (InstallToRenderers(silent: true))
                EditorPrefs.SetBool(PrefKey, true);
        };
    }

    [MenuItem("Schweeper/Setup Neon Outline (Add to Renderers)", false, 40)]
    public static void InstallFromMenu()
    {
        bool ok = InstallToRenderers(silent: false);
        if (ok)
        {
            EditorPrefs.SetBool(PrefKey, true);
            SelectPCRenderer();
        }
    }

    [MenuItem("Schweeper/Select PC Renderer (Outline Settings)", false, 41)]
    public static void SelectPCRenderer()
    {
        var pcRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPaths[0]);
        if (pcRenderer != null)
        {
            Selection.activeObject = pcRenderer;
            EditorGUIUtility.PingObject(pcRenderer);
        }
    }

    private static bool InstallToRenderers(bool silent)
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null)
            shader = Shader.Find("Schweeper/NeonOutline");

        if (shader == null)
        {
            if (!silent)
                Debug.LogError("[NeonOutlineSetup] Shader Schweeper/NeonOutline tidak ditemukan di " + ShaderPath);
            return false;
        }

        int addedCount = 0;
        foreach (string path in RendererPaths)
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
            if (rendererData == null)
                continue;

            if (EnsureFeatureOnRenderer(rendererData, shader))
                addedCount++;
        }

        if (addedCount > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[NeonOutlineSetup] NeonOutlineRendererFeature berhasil ditambahkan ke {addedCount} URP Renderer.");
        }
        else if (!silent)
        {
            Debug.Log("[NeonOutlineSetup] NeonOutlineRendererFeature sudah terpasang di PC_Renderer & Mobile_Renderer.");
        }

        return true;
    }

    private static bool EnsureFeatureOnRenderer(ScriptableRendererData rendererData, Shader shader)
    {
        foreach (var existing in rendererData.rendererFeatures)
        {
            if (existing is NeonOutlineRendererFeature neon)
            {
                if (neon.settings.outlineShader == null)
                {
                    neon.settings.outlineShader = shader;
                    EditorUtility.SetDirty(neon);
                    EditorUtility.SetDirty(rendererData);
                }
                return false;
            }
        }

        var feature = ScriptableObject.CreateInstance<NeonOutlineRendererFeature>();
        feature.name = nameof(NeonOutlineRendererFeature);
        feature.hideFlags |= HideFlags.HideInHierarchy;
        feature.settings.outlineShader = shader;

        AssetDatabase.AddObjectToAsset(feature, rendererData);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

        var so = new SerializedObject(rendererData);
        so.Update();

        SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
        SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

        int newIndex = featuresProp.arraySize;
        featuresProp.arraySize = newIndex + 1;
        featuresProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = feature;

        int mapIndex = mapProp.arraySize;
        mapProp.arraySize = mapIndex + 1;
        mapProp.GetArrayElementAtIndex(mapIndex).longValue = localId;

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(feature);
        EditorUtility.SetDirty(rendererData);
        rendererData.SetDirty();

        return true;
    }
}
