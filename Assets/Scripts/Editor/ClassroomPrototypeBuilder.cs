using System;
using System.IO;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeBuilder
{
    public const string ScenePath = "Assets/Scenes/ClassroomPrototype.unity";
    private const string MaterialFolder = "Assets/Art/Prototype/Materials";
    private const string ProfilePath = "Assets/Settings/ClassroomPrototypeVolume.asset";
    private static readonly Color Ink = new Color(0.12f, 0.19f, 0.22f);

    [MenuItem("Prototype/01 Create classroom")]
    public static void CreateClassroom()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play mode before creating the classroom.");
        if (File.Exists(ScenePath))
            throw new InvalidOperationException("The classroom already exists. Open it from Prototype/Open classroom; edit PlaceholderArt to replace the art.");
        if (SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save the current scene before creating the classroom.");

        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Settings");
        EnsureFolder("Assets/Scenes");
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            throw new InvalidOperationException("Import TMP essentials first with TMP_PackageResourceImporter.ImportResources(true, false, false).");

        int mobileQuality = Array.IndexOf(QualitySettings.names, "Mobile");
        if (mobileQuality >= 0)
            QualitySettings.SetQualityLevel(mobileQuality, true);
        if (GraphicsSettings.currentRenderPipeline == null)
            throw new InvalidOperationException("An active URP asset is required.");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var art = new GameObject("PlaceholderArt").transform;
        var room = Group("Room", art);
        var furniture = Group("Furniture", art);
        var people = Group("People", art);
        var outdoors = Group("Outdoors", art);

        Material wall = Material("Wall", new Color(0.85f, 0.85f, 0.78f));
        Material trim = Material("Trim", new Color(0.47f, 0.59f, 0.57f));
        Material floor = Material("Floor", new Color(0.56f, 0.51f, 0.43f));
        Material wood = Material("Desk", new Color(0.68f, 0.49f, 0.30f));
        Material metal = Material("Metal", new Color(0.19f, 0.25f, 0.28f));
        Material board = Material("Board", new Color(0.08f, 0.24f, 0.22f));
        Material paper = Material("Paper", new Color(0.94f, 0.91f, 0.81f));
        Material skin = Material("Skin", new Color(0.72f, 0.48f, 0.32f));
        Material dark = Material("Dark", new Color(0.10f, 0.12f, 0.14f));
        Material teacherColor = Material("Teacher", new Color(0.33f, 0.45f, 0.62f));
        Material studentColor = Material("Students", new Color(0.63f, 0.39f, 0.26f));
        Material focusedColor = Material("FocusedStudent", new Color(0.38f, 0.50f, 0.38f));
        Material grass = Material("Grass", new Color(0.39f, 0.52f, 0.35f));
        Material road = Material("Road", new Color(0.29f, 0.32f, 0.34f));
        Material carColor = Material("Car", new Color(0.35f, 0.48f, 0.61f));

        Box("Floor", room, new Vector3(0, -0.12f, 0), new Vector3(10.2f, 0.24f, 12.2f), floor);
        Box("FrontWall", room, new Vector3(0, 1.8f, 6), new Vector3(10.2f, 3.6f, 0.2f), wall);
        Box("BackWall", room, new Vector3(0, 1.8f, -6), new Vector3(10.2f, 3.6f, 0.2f), wall);
        Box("LeftWall", room, new Vector3(-5, 1.8f, 0), new Vector3(0.2f, 3.6f, 12), wall);
        Box("LeftTrim", room, new Vector3(-4.88f, 0.55f, 0), new Vector3(0.04f, 1.1f, 12), trim);
        Box("WindowSillWall", room, new Vector3(5, 0.5f, 0), new Vector3(0.2f, 1, 12), wall);
        Box("WindowHeaderWall", room, new Vector3(5, 3.3f, 0), new Vector3(0.2f, 0.6f, 12), wall);
        Box("WindowBackWall", room, new Vector3(5, 2, -3.5f), new Vector3(0.2f, 2, 5), wall);
        Box("WindowFrontWall", room, new Vector3(5, 2, 4.5f), new Vector3(0.2f, 2, 3), wall);
        foreach (float z in new[] { -1f, 1f, 3f })
            Box("WindowFrame", room, new Vector3(4.86f, 2, z), new Vector3(0.18f, 2, 0.09f), trim);
        foreach (float y in new[] { 1f, 3f })
            Box("WindowFrame", room, new Vector3(4.86f, y, 1), new Vector3(0.24f, 0.10f, 4.2f), trim);
        Box("Ceiling", room, new Vector3(0, 3.65f, 0), new Vector3(10.2f, 0.1f, 12.2f), paper)
            .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Box("BoardFrame", room, new Vector3(0, 2.05f, 5.82f), new Vector3(5.5f, 1.8f, 0.16f), wood);
        Box("Board", room, new Vector3(0, 2.05f, 5.71f), new Vector3(5.3f, 1.6f, 0.08f), board);
        WorldText("BoardText", room, new Vector3(0, 2.1f, 5.65f), new Vector2(4.7f, 1.3f), "CLASSROOM\nListen to the teacher", 2.8f, Color.white);
        Box("Door", room, new Vector3(-2.8f, 1.15f, -5.86f), new Vector3(1.3f, 2.3f, 0.1f), wood);
        Box("DoorWindow", room, new Vector3(-2.8f, 1.65f, -5.79f), new Vector3(0.7f, 0.65f, 0.03f), trim);

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                Vector3 position = new Vector3((column - 1) * 2.5f, 0, -2.35f + row * 2.3f);
                Desk($"Desk_{row}_{column}", furniture, position, wood, metal, paper);
            }
        }
        Desk("TeacherDesk", furniture, new Vector3(0, 0, 3.8f), wood, metal, paper);
        Person("Teacher", people, new Vector3(0.9f, 0, 4.55f), false, 0f, teacherColor, skin, dark);
        Person("TalkingStudent", people, new Vector3(-2.5f, 0, -0.65f), true, 145f, studentColor, skin, dark);
        Person("TalkingFriend", people, new Vector3(-2.5f, 0, 1.65f), true, 205f, studentColor, skin, dark);
        Person("FocusedStudent", people, new Vector3(2.5f, 0, 1.65f), true, 180f, focusedColor, skin, dark);

        Box("Lawn", outdoors, new Vector3(11, -0.15f, 0), new Vector3(12, 0.2f, 40), grass);
        Box("Road", outdoors, new Vector3(8.2f, 0, 0), new Vector3(3.3f, 0.05f, 40), road);
        for (int i = -6; i <= 6; i++)
            Box("RoadMark", outdoors, new Vector3(8.2f, 0.04f, i * 3), new Vector3(0.09f, 0.02f, 1.5f), paper);
        var car = Group("Car", outdoors);
        car.localPosition = new Vector3(8.2f, 0, 1);
        Box("Body", car, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.45f, 2.2f), carColor);
        Box("Cabin", car, new Vector3(0, 0.86f, 0), new Vector3(1.05f, 0.4f, 1.1f), trim);
        foreach (float x in new[] { -0.6f, 0.6f })
            foreach (float z in new[] { -0.7f, 0.7f })
                Shape("Wheel", car, PrimitiveType.Sphere, new Vector3(x, 0.25f, z), new Vector3(0.25f, 0.45f, 0.45f), dark);
        for (int i = 0; i < 4; i++)
            Box("DistantBuilding", outdoors, new Vector3(15, 2, -9 + i * 7), new Vector3(3, 4, 4), trim);

        var targets = new GameObject("DistractionTargets").transform;
        Marker("TeacherTarget", targets, new Vector3(0.9f, 1.6f, 4.55f));
        Marker("TalkingTarget", targets, new Vector3(-2.5f, 1.3f, -0.65f));
        Marker("FocusedTarget", targets, new Vector3(2.5f, 1.3f, 1.65f));
        Marker("WindowTarget", targets, new Vector3(4.86f, 1.8f, 1));

        var seat = new GameObject("StudentSeat").transform;
        seat.position = new Vector3(0, 1.22f, -3.25f);
        var attentionOffset = Group("AttentionOffset", seat);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(attentionOffset, false);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 65f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 70f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.64f, 0.77f, 0.84f);
        camera.allowHDR = true;
        camera.allowMSAA = true;
        var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing = true;
        cameraData.volumeLayerMask = 1;
        cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        PhoneLookController look = cameraObject.AddComponent<PhoneLookController>();
        look.SetAttentionOffset(attentionOffset);
        CreateLighting();
        CreateUI(look);

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.productName = "Classroom Prototype";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.artistsv2.classroomprototype");
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = seat.gameObject;
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, 1.5f, 0), Quaternion.Euler(25, 15, 0), 10);
        Debug.Log("Classroom prototype ready. Press Play, then Begin. Drag to look around; R faces the teacher.");
    }

    [MenuItem("Prototype/Open classroom")]
    public static void OpenClassroom()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }

    private static void CreateLighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.70f);
        var sun = new GameObject("Daylight", typeof(Light));
        sun.transform.rotation = Quaternion.Euler(45, -25, 0);
        Light light = sun.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.shadows = LightShadows.Soft;
        RenderSettings.sun = light;

        var fill = new GameObject("ClassroomFill", typeof(Light));
        fill.transform.position = new Vector3(0, 2.8f, 0);
        Light fillLight = fill.GetComponent<Light>();
        fillLight.type = LightType.Point;
        fillLight.intensity = 3f;
        fillLight.range = 15f;
        fillLight.shadows = LightShadows.None;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            var tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.15f);
            bloom.threshold.Override(1.1f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.08f);
            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
        }
        var volume = new GameObject("Global Volume", typeof(Volume)).GetComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    private static void CreateUI(PhoneLookController look)
    {
        var canvasObject = new GameObject("PrototypeUI", typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster), typeof(PrototypeSession));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        var safe = UIObject("SafeArea", canvasObject.transform);
        Stretch(safe);
        var hud = UIObject("HUD", safe);
        Stretch(hud);
        var top = Panel("Task", hud, new Color(0.97f, 0.96f, 0.91f, 0.95f));
        Anchored(top, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(430, 80));
        TMP_Text task = UIText("TaskText", top, "Look around the classroom", 27, Ink);
        Inset(task.rectTransform, 18, 12);
        var hintPanel = Panel("InputHint", hud, new Color(0.97f, 0.96f, 0.91f, 0.94f));
        Anchored(hintPanel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(690, 68));
        TMP_Text hint = UIText("Hint", hintPanel, "Drag to look around. Press R to face the teacher.", 22, Ink);
        Inset(hint.rectTransform, 16, 8);
        var recenter = UIButton("FaceTeacher", hud, "Face teacher", new Color(0.19f, 0.36f, 0.36f), Color.white);
        Anchored(recenter.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-230, 24), new Vector2(198, 68));
        var pause = UIButton("Pause", hud, "Pause / stop", Ink, Color.white);
        Anchored(pause.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(190, 68));

        var panel = Panel("SessionPanel", safe, new Color(0.06f, 0.12f, 0.15f, 0.76f), true);
        Stretch(panel);
        var card = Panel("Card", panel, new Color(0.97f, 0.96f, 0.91f));
        card.anchorMin = new Vector2(0.15f, 0.08f);
        card.anchorMax = new Vector2(0.85f, 0.92f);
        card.offsetMin = card.offsetMax = Vector2.zero;
        var content = UIObject("Content", card);
        Stretch(content);
        var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(46, 46, 28, 28);
        layout.spacing = 16;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        TMP_Text eyebrow = UIText("Eyebrow", content, "CLASSROOM EXPERIENCE", 19, new Color(0.33f, 0.43f, 0.43f));
        Height(eyebrow.gameObject, 28);
        TMP_Text title = UIText("Title", content, "A seat in the classroom", 39, Ink);
        title.fontStyle = FontStyles.Bold;
        Height(title.gameObject, 58);
        TMP_Text message = UIText("Message", content, "", 25, Ink);
        message.verticalAlignment = VerticalAlignmentOptions.Top;
        var messageLayout = message.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        messageLayout.minHeight = 145;
        messageLayout.flexibleHeight = 1;
        var buttons = UIObject("Buttons", content);
        Height(buttons.gameObject, 66);
        var buttonsLayout = buttons.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        buttonsLayout.spacing = 18;
        buttonsLayout.childControlWidth = buttonsLayout.childControlHeight = true;
        buttonsLayout.childForceExpandWidth = true;
        var primary = UIButton("BeginOrContinue", buttons, "Begin", new Color(0.19f, 0.36f, 0.36f), Color.white);
        var end = UIButton("EndSession", buttons, "End session", new Color(0.83f, 0.86f, 0.83f), Ink);
        end.gameObject.SetActive(false);
        var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var session = new SerializedObject(canvasObject.GetComponent<PrototypeSession>());
        Assign(session, "look", look);
        Assign(session, "safeArea", safe);
        Assign(session, "sessionPanel", panel.gameObject);
        Assign(session, "hud", hud.gameObject);
        Assign(session, "title", title);
        Assign(session, "message", message);
        Assign(session, "primaryLabel", primary.GetComponentInChildren<TMP_Text>());
        Assign(session, "inputHint", hint);
        Assign(session, "primaryButton", primary);
        Assign(session, "endButton", end);
        Assign(session, "recenterButton", recenter);
        Assign(session, "pauseButton", pause);
        session.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Assign(SerializedObject target, string name, UnityEngine.Object value) =>
        target.FindProperty(name).objectReferenceValue = value;

    private static void Desk(string name, Transform parent, Vector3 position, Material wood, Material metal, Material paper)
    {
        var root = Group(name, parent);
        root.localPosition = position;
        Box("Top", root, new Vector3(0, 0.78f, 0), new Vector3(1.45f, 0.10f, 0.8f), wood);
        foreach (float x in new[] { -0.58f, 0.58f })
            foreach (float z in new[] { -0.27f, 0.27f })
                Box("Leg", root, new Vector3(x, 0.37f, z), new Vector3(0.06f, 0.74f, 0.06f), metal);
        Box("Paper", root, new Vector3(0, 0.838f, 0), new Vector3(0.34f, 0.012f, 0.43f), paper);
        Box("ChairSeat", root, new Vector3(0, 0.43f, -0.68f), new Vector3(0.6f, 0.08f, 0.52f), wood);
        Box("ChairBack", root, new Vector3(0, 0.74f, -0.94f), new Vector3(0.6f, 0.55f, 0.08f), wood);
        Box("ChairBase", root, new Vector3(0, 0.21f, -0.68f), new Vector3(0.40f, 0.42f, 0.34f), metal);
    }

    private static void Person(string name, Transform parent, Vector3 position, bool seated, float yaw, Material clothing, Material skin, Material hair)
    {
        var root = Group(name, parent);
        root.localPosition = position;
        root.localRotation = Quaternion.Euler(0, yaw, 0);
        float head = seated ? 1.30f : 1.64f;
        float torso = seated ? 0.91f : 1.13f;
        Shape("Torso", root, PrimitiveType.Capsule, new Vector3(0, torso, 0), new Vector3(0.43f, 0.30f, 0.28f), clothing);
        Shape("Head", root, PrimitiveType.Sphere, new Vector3(0, head, 0), new Vector3(0.34f, 0.38f, 0.34f), skin);
        Shape("Hair", root, PrimitiveType.Sphere, new Vector3(0, head + 0.12f, 0.02f), new Vector3(0.35f, 0.17f, 0.34f), hair);
        foreach (float x in new[] { -0.065f, 0.065f })
            Shape("Eye", root, PrimitiveType.Sphere, new Vector3(x, head + 0.02f, -0.16f), Vector3.one * 0.035f, hair);
        foreach (float x in new[] { -0.27f, 0.27f })
            Box("Arm", root, new Vector3(x, torso - 0.05f, 0), new Vector3(0.13f, 0.46f, 0.14f), clothing);
        foreach (float x in new[] { -0.13f, 0.13f })
            Box("Leg", root, new Vector3(x, seated ? 0.34f : 0.44f, 0), new Vector3(0.17f, seated ? 0.58f : 0.84f, 0.19f), hair);
    }

    private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material) =>
        Shape(name, parent, PrimitiveType.Cube, position, scale, material);

    private static GameObject Shape(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void Marker(string name, Transform parent, Vector3 position)
    {
        Group(name, parent).position = position;
    }

    private static Material Material(string name, Color color)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;
        material = new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial) { name = name, color = color };
        material.SetFloat("_Smoothness", 0.12f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void WorldText(string name, Transform parent, Vector3 position, Vector2 size, string value, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        var text = go.GetComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = size;
    }

    private static RectTransform UIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static RectTransform Panel(string name, Transform parent, Color color, bool raycast = false)
    {
        var rect = UIObject(name, parent);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return rect;
    }

    private static TMP_Text UIText(string name, Transform parent, string value, int size, Color color)
    {
        var rect = UIObject(name, parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Left;
        text.verticalAlignment = VerticalAlignmentOptions.Middle;
        text.raycastTarget = false;
        return text;
    }

    private static UnityEngine.UI.Button UIButton(string name, Transform parent, string label, Color background, Color foreground)
    {
        var rect = Panel(name, parent, background, true);
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
        var text = UIText("Label", rect, label, 25, foreground);
        text.alignment = TextAlignmentOptions.Center;
        Inset(text.rectTransform, 12, 8);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Inset(RectTransform rect, float x, float y)
    {
        Stretch(rect);
        rect.offsetMin = new Vector2(x, y);
        rect.offsetMax = new Vector2(-x, -y);
    }

    private static void Anchored(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Height(GameObject go, float height)
    {
        var element = go.AddComponent<UnityEngine.UI.LayoutElement>();
        element.minHeight = element.preferredHeight = height;
        element.flexibleHeight = 0;
    }
}
