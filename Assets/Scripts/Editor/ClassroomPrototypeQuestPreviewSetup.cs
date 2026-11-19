using System;
using ClassroomPrototype;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

public static class ClassroomPrototypeQuestPreviewSetup
{
    [MenuItem("Prototype/15 Prepare Quest Link preview")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var desktop = UnityEngine.Object.FindFirstObjectByType<DesktopLookController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        if (mode == null || desktop == null || session == null)
            throw new InvalidOperationException("Install the Desktop/VR mode foundation first.");
        ConfigureWindowsXR();

        var root = GameObject.Find("StudentSeatVR");
        if (root == null) root = new GameObject("StudentSeatVR");
        var origin = GetOrAdd<XROrigin>(root);
        var offset = Child(root.transform, "Camera Offset");
        var head = Child(offset, "Head Camera");
        head.tag = "MainCamera";
        var camera = GetOrAdd<Camera>(head.gameObject);
        camera.CopyFrom(desktop.ViewCamera);
        camera.stereoTargetEye = StereoTargetEyeMask.Both;
        camera.nearClipPlane = .05f;
        camera.enabled = false;
        GetOrAdd<AudioListener>(head.gameObject).enabled = false;
        GetOrAdd<UniversalAdditionalCameraData>(head.gameObject).allowXRRendering = true;

        var driver = GetOrAdd<TrackedPoseDriver>(head.gameObject);
        driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        driver.positionInput = new InputActionProperty(new InputAction("Head position", InputActionType.Value,
            "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
        driver.rotationInput = new InputActionProperty(new InputAction("Head rotation", InputActionType.Value,
            "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
        driver.trackingStateInput = new InputActionProperty(new InputAction("Head tracking", InputActionType.Value,
            "<XRHMD>/trackingState", expectedControlType: "Integer"));
        origin.Camera = camera;
        origin.CameraFloorOffsetObject = offset.gameObject;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        origin.CameraYOffset = 0;

        var anchor = GameObject.Find("VRSeatAnchor");
        if (anchor == null)
        {
            anchor = new GameObject("VRSeatAnchor");
            anchor.transform.SetPositionAndRotation(desktop.ViewCamera.transform.position,
                Quaternion.Euler(0, desktop.ViewCamera.transform.eulerAngles.y, 0));
        }
        root.transform.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
        var provider = GetOrAdd<QuestPreviewViewController>(root);
        Assign(provider, "origin", origin);
        Assign(provider, "headsetCamera", camera);
        Assign(provider, "seatAnchor", anchor.transform);
        Assign(provider, "session", session);
        Assign(mode, "vrView", provider);
        // Mode selection remains under the developer's control.
        EditorSceneManager.MarkSceneDirty(scene);
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = mode.gameObject;
        Debug.Log("Quest Link preview installed. Choose VR before Play; Desktop does not start XR.");
    }

    private static void ConfigureWindowsXR()
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget targets) || targets == null)
        {
            targets = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
            AssetDatabase.CreateAsset(targets, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, targets, true);
        }
        var group = BuildTargetGroup.Standalone;
        if (!targets.HasSettingsForBuildTarget(group)) targets.CreateDefaultSettingsForBuildTarget(group);
        if (!targets.HasManagerSettingsForBuildTarget(group)) targets.CreateDefaultManagerSettingsForBuildTarget(group);
        var general = targets.SettingsForBuildTarget(group);
        var manager = targets.ManagerSettingsForBuildTarget(group);
        general.InitManagerOnStart = false;
        manager.automaticLoading = false;
        manager.automaticRunning = false;
        if (!XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group))
            throw new InvalidOperationException("Could not assign the Windows OpenXR loader.");
        targets.SetSettingsForBuildTarget(group, general);
        FeatureHelpers.RefreshFeatures(group);
        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (settings == null) throw new InvalidOperationException("OpenXR settings are missing.");
        settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        var touch = settings.GetFeature<OculusTouchControllerProfile>();
        if (touch == null) throw new InvalidOperationException("Oculus Touch profile is missing.");
        touch.enabled = true;
        EditorUtility.SetDirty(touch);
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(targets);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        var component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static Transform Child(Transform parent, string name)
    {
        var result = parent.Find(name);
        if (result != null) return result;
        result = new GameObject(name).transform;
        result.SetParent(parent, false);
        return result;
    }

    private static void Assign(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(property).objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
