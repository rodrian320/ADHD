using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

public static class ClassroomPrototypeVRUISetup
{
    [MenuItem("Prototype/16 Prepare VR menus and subtitles")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var xrSettings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
        var touchPlus = xrSettings.GetFeature<MetaQuestTouchPlusControllerProfile>();
        touchPlus.enabled = true;
        if (!touchPlus.enabled)
            throw new InvalidOperationException("Stop the active OpenXR session before configuring controller profiles.");
        EditorUtility.SetDirty(touchPlus);
        EditorUtility.SetDirty(xrSettings);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var canvas = session.GetComponent<Canvas>();
        var events = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
        var cameraOffset = GameObject.Find("StudentSeatVR").transform.Find("Camera Offset");
        var adapter = GetOrAdd<VRClassroomUI>(mode.gameObject);
        var manager = GetOrAdd<XRInteractionManager>(mode.gameObject);
        var xrInput = GetOrAdd<XRUIInputModule>(events.gameObject);
        xrInput.enabled = false;
        xrInput.activeInputMode = XRUIInputModule.ActiveInputMode.InputSystemActions;
        xrInput.enableXRInput = xrInput.enableMouseInput = true;
        xrInput.enableTouchInput = xrInput.enableGamepadInput = xrInput.enableJoystickInput = false;
        xrInput.enableBuiltinActionsAsFallback = true;
        xrInput.bypassUIToolkitEvents = true;
        var raycaster = GetOrAdd<TrackedDeviceGraphicRaycaster>(canvas.gameObject);
        raycaster.checkFor2DOcclusion = raycaster.checkFor3DOcclusion = false;
        raycaster.enabled = false;
        foreach (var item in canvas.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = 5;

        var panel = Material("VRPanel", "Classroom/VR Panel");
        var lineMaterial = Material("VRPointer", "Classroom/VR Panel");
        lineMaterial.renderQueue = 3100;
        EditorUtility.SetDirty(lineMaterial);
        var shader = Shader.Find("Classroom/VR Text");
        if (shader == null) throw new InvalidOperationException("VR text shader failed to import.");
        Assign(adapter, "mode", mode);
        Assign(adapter, "session", session);
        Assign(adapter, "mainCanvas", canvas);
        Assign(adapter, "menuSeatAnchor", GameObject.Find("VRSeatAnchor").transform);
        Assign(adapter, "hud", canvas.transform.Find("SafeArea/HUD"));
        Assign(adapter, "sessionPanel", canvas.transform.Find("SafeArea/SessionPanel"));
        Assign(adapter, "menuCard", canvas.transform.Find("SafeArea/SessionPanel/Card"));
        Assign(adapter, "curtain", canvas.transform.Find("OpeningCurtain").gameObject);
        Assign(adapter, "desktopInput", events.GetComponent<InputSystemUIInputModule>());
        Assign(adapter, "xrInput", xrInput);
        Assign(adapter, "textShader", shader);
        Assign(adapter, "panelMaterial", panel);
        var left = CreatePointer(cameraOffset, "Left UI Pointer", "LeftHand", adapter, manager, lineMaterial);
        var right = CreatePointer(cameraOffset, "Right UI Pointer", "RightHand", adapter, manager, lineMaterial);
        var data = new SerializedObject(adapter);
        var hands = data.FindProperty("controllers");
        hands.arraySize = 2;
        hands.GetArrayElementAtIndex(0).objectReferenceValue = left;
        hands.GetArrayElementAtIndex(1).objectReferenceValue = right;
        data.ApplyModifiedPropertiesWithoutUndo();
        FitBoardText(shader);
        EditorSceneManager.MarkSceneDirty(scene);
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("VR UI installed: spatial menus, subtitles, two controller pointers and fitted board text.");
    }

    private static GameObject CreatePointer(Transform parent, string name, string hand, VRClassroomUI ui,
        XRInteractionManager manager, Material lineMaterial)
    {
        var child = parent.Find(name);
        var root = child != null ? child.gameObject : new GameObject(name);
        root.SetActive(false);
        root.transform.SetParent(parent, false);
        string device = "<XRController>{" + hand + "}/";
        var driver = GetOrAdd<TrackedPoseDriver>(root);
        driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        driver.positionInput = new InputActionProperty(new InputAction(name + " position", InputActionType.Value, device + "pointerPosition", expectedControlType: "Vector3"));
        driver.rotationInput = new InputActionProperty(new InputAction(name + " rotation", InputActionType.Value, device + "pointerRotation", expectedControlType: "Quaternion"));
        driver.trackingStateInput = new InputActionProperty(new InputAction(name + " tracking", InputActionType.Value, device + "trackingState", expectedControlType: "Integer"));
        ControllerPoseBindings.Ensure(driver);
        var ray = GetOrAdd<XRRayInteractor>(root);
        ray.interactionManager = manager;
        ray.lineType = XRRayInteractor.LineType.StraightLine;
        ray.rayOriginTransform = root.transform;
        ray.maxRaycastDistance = 5;
        ray.raycastMask = 1 << 5;
        ray.interactionLayers = 0;
        ray.enableUIInteraction = true;
        ray.blockUIOnInteractableSelection = false;
        ray.uiPressInput = new XRInputButtonReader(name + " press", name + " trigger", inputSourceMode: XRInputButtonReader.InputSourceMode.InputAction)
        {
            inputActionPerformed = new InputAction(name + " press", InputActionType.Button, device + "triggerPressed"),
            inputActionValue = new InputAction(name + " trigger", InputActionType.Value, device + "trigger")
        };
        var line = GetOrAdd<LineRenderer>(root);
        line.sharedMaterial = lineMaterial;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        var visual = GetOrAdd<XRInteractorLineVisual>(root);
        visual.lineWidth = .004f;
        visual.lineLength = 5;
        visual.smoothMovement = false;
        visual.stopLineAtFirstRaycastHit = true;
        visual.validColorGradient = Gradient(new Color(.3f, 1, .8f));
        visual.invalidColorGradient = Gradient(new Color(.65f, .8f, 1, .7f));
        var pointer = GetOrAdd<QuestUIPointer>(root);
        Assign(pointer, "ui", ui);
        Assign(pointer, "ray", ray);
        Assign(pointer, "line", visual);
        pointer.TrackingInput = new InputAction(name + " tracked", InputActionType.Value, device + "isTracked");
        EditorUtility.SetDirty(pointer);
        return root;
    }

    private static void FitBoardText(Shader shader)
    {
        var board = GameObject.Find("PlaceholderArt/Room/Board").transform;
        var text = GameObject.Find("PlaceholderArt/Room/BoardText").GetComponent<TextMeshPro>();
        text.transform.SetPositionAndRotation(board.TransformPoint(new Vector3(0, 0, -.5f)) - board.forward * .03f, board.rotation);
        text.transform.localScale = Vector3.one;
        text.rectTransform.sizeDelta = new Vector2(Mathf.Abs(board.lossyScale.x) - .5f, Mathf.Abs(board.lossyScale.y) - .2f);
        text.margin = new Vector4(.1f, .06f, .1f, .06f);
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 3.2f;
        text.fontSizeMax = 4;
        text.fontSize = 4;
        const string path = "Assets/Art/Prototype/Materials/BoardTextVR.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(text.fontSharedMaterial) { name = "BoardTextVR", shader = shader };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetFloat("_ZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
        text.fontSharedMaterial = material;
        text.ForceMeshUpdate();
        EditorUtility.SetDirty(material);
        EditorUtility.SetDirty(text);
    }

    private static Gradient Gradient(Color color) => new Gradient
    {
        colorKeys = new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
        alphaKeys = new[] { new GradientAlphaKey(color.a, 0), new GradientAlphaKey(color.a, 1) }
    };
    private static Material Material(string name, string shaderName)
    {
        string path = "Assets/Art/Prototype/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new InvalidOperationException("Shader missing: " + shaderName);
        material = new Material(shader) { name = name };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
    private static T GetOrAdd<T>(GameObject target) where T : Component
    { var component = target.GetComponent<T>(); return component != null ? component : target.AddComponent<T>(); }
    private static void Assign(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(name).objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
