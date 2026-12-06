using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

public static class QuestBuild
{
    private const string ScenePath = "Assets/VboneQuest.unity";
    private const string SceneAssets = "Assets/LabAssets";

    public static void Prepare()
    {
        ConfigureXR();
        PlayerSettings.companyName = "Vbone";
        PlayerSettings.productName = "Vbone Anatomy Lab";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "edu.vbone.anatomylab");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        var project = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        var player = new SerializedObject(project[0]);
        player.FindProperty("activeInputHandler").intValue = 1;
        player.ApplyModifiedPropertiesWithoutUndo();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.36f, .42f, .49f);
        LightAt("Soft key", new Vector3(39, -25, 0), new Color(1, .93f, .82f), .95f);
        LightAt("Fill", new Vector3(24, 156, 0), new Color(.48f, .72f, 1), .5f);
        var lab = new GameObject("Vbone Quest Lab").AddComponent<QuestLab>();
        AuthorObjects(lab);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save " + ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("VBONE QUEST: Android OpenXR, Touch Plus and scene prepared.");
    }

    public static void SaveEditableScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var lab = scene.GetRootGameObjects().Select(root => root.GetComponent<QuestLab>()).Single(item => item != null);
        var settings = new SerializedObject(lab);
        if (settings.FindProperty("board").objectReferenceValue == null)
        {
            AuthorObjects(lab);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the editable scene.");
            AssetDatabase.SaveAssets();
        }

        scene = EditorSceneManager.OpenScene(ScenePath);
        var roots = scene.GetRootGameObjects();
        foreach (string name in new[] { "XR Origin", "XR Interaction Manager", "XR Event System" })
            if (roots.Count(root => root.name == name) != 1)
                throw new InvalidOperationException("Expected one saved " + name);
        var savedLab = roots.Select(root => root.GetComponent<QuestLab>()).Single(item => item != null);
        var saved = new SerializedObject(savedLab);
        if (saved.FindProperty("intro").objectReferenceValue == null ||
            saved.FindProperty("enterLabButton").objectReferenceValue == null)
            throw new InvalidOperationException("Welcome panel was not saved.");
        Debug.Log("VBONE QUEST: reloaded editable XR scene with rig and welcome panel.");
    }

    private static void AuthorObjects(QuestLab lab)
    {
        if (!AssetDatabase.IsValidFolder(SceneAssets))
            AssetDatabase.CreateFolder("Assets", "LabAssets");
        var settings = new SerializedObject(lab);
        settings.FindProperty("specimenShader").objectReferenceValue = Shader.Find("Standard");
        settings.FindProperty("rayShader").objectReferenceValue = Shader.Find("Sprites/Default");
        settings.ApplyModifiedPropertiesWithoutUndo();
        lab.CreateSceneObjects((name, material) =>
        {
            var path = SceneAssets + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(material);
                return existing;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }, mesh => AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(SceneAssets + "/" + mesh.name + ".asset")));
        EditorUtility.SetDirty(lab);
    }

    private static void ConfigureXR()
    {
        const string assetPath = "Assets/XR/XRGeneralSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(assetPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, assetPath);
        }
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
        const BuildTargetGroup android = BuildTargetGroup.Android;
        if (!settings.HasManagerSettingsForBuildTarget(android))
            settings.CreateDefaultManagerSettingsForBuildTarget(android);
        var general = settings.SettingsForBuildTarget(android);
        general.InitManagerOnStart = true;
        if (!XRPackageMetadataStore.AssignLoader(general.Manager, typeof(OpenXRLoader).FullName, android))
            throw new InvalidOperationException("Could not assign Android OpenXR loader.");

        var packageSettings = AssetDatabase.LoadMainAssetAtPath("Assets/XR/Settings/OpenXR Package Settings.asset");
        if (packageSettings == null) throw new InvalidOperationException("Missing OpenXR package settings asset.");
        EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4", packageSettings, true);
        var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(android);
        if (xr == null) throw new InvalidOperationException("Missing OpenXR settings for Android.");
        xr.GetFeature<MetaQuestFeature>().enabled = true;
        xr.GetFeature<MetaQuestTouchPlusControllerProfile>().enabled = true;
        xr.GetFeature<OculusTouchControllerProfile>().enabled = true;
        EditorUtility.SetDirty(xr);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(settings);
    }

    public static void Build()
    {
        string path = Environment.GetEnvironmentVariable("VBONE_QUEST_APK");
        if (string.IsNullOrEmpty(path))
            throw new InvalidOperationException("Set VBONE_QUEST_APK to the full APK path.");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        BuildTo(path);
    }

    [MenuItem("Vbone/Build Quest APK")]
    private static void BuildFromMenu()
    {
        string path = EditorUtility.SaveFilePanel("Build Quest APK", "", "Vbone_Quest3", "apk");
        if (string.IsNullOrEmpty(path)) return;
        BuildTo(path);
    }

    private static void BuildTo(string path)
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Android build result: " + report.summary.result);
        Debug.Log("VBONE QUEST: APK built at " + path);
    }

    private static void LightAt(string name, Vector3 rotation, Color color, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(rotation);
        light.color = color;
        light.intensity = intensity;
    }
}
