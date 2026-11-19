using System;
using System.IO;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep8Setup
{
    private const string AudioFolder = "Assets/Audio/Sequence8/";
    private static PrototypeSession session;
    [MenuItem("Prototype/08 Install ten-part classroom sequence")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        if (director == null || session == null) throw new InvalidOperationException("Complete the existing classroom first.");
        var data = new SerializedObject(director);
        if (data.FindProperty("distractions").arraySize == 10 && data.FindProperty("dialoguePanel").objectReferenceValue != null)
        { Selection.activeGameObject = director.gameObject; return; }
        foreach (string file in Directory.GetFiles(AudioFolder, "*.wav"))
        {
            var importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("Import audio first: " + file);
            importer.forceToMono = true;
            var sample = importer.defaultSampleSettings;
            sample.preloadAudioData = true;
            sample.loadType = AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat = AudioCompressionFormat.Vorbis;
            sample.quality = .8f;
            importer.defaultSampleSettings = sample;
            importer.SaveAndReimport();
        }
        var teacherTarget = Require("DistractionTargets/TeacherTarget");
        var talkingTarget = Require("DistractionTargets/TalkingTarget");
        var focusedTarget = Require("DistractionTargets/FocusedTarget");
        var teacher = data.FindProperty("teacherInstruction").objectReferenceValue as AudioSource;
        Undo.RecordObject(teacher, "Update classroom lesson");
        teacher.clip = Clip("Lesson");
        teacher.volume = .66f;
        var narrator = Source("SequenceInnerVoice", director.transform, null, .86f, false);
        var teacherDialogue = Source("TeacherDialogue", teacherTarget, null, .9f);
        var studentDialogue = Source("StudentAnswer", focusedTarget, Clip("StudentAnswer"), .85f);
        var chat = talkingTarget.Find("ClassmateConversation").GetComponent<AudioSource>();
        Undo.RecordObject(chat, "Update game conversation");
        chat.clip = Clip("GameConversation");
        chat.volume = .72f;
        BindMotion(Require("PlaceholderArt/People/Teacher"), "dialogue", teacherDialogue);
        BindMotion(Require("PlaceholderArt/People/FocusedStudent"), "dialogue", studentDialogue);

        var props = Group("SequenceProps", Require("PlaceholderArt"), Vector3.zero);
        var bag = Group("Backpack", props, new Vector3(-1.0f, 0, -2.8f));
        Box("Body", bag, new Vector3(0,.28f,0), new Vector3(.4f,.5f,.22f), "Teacher");
        Box("FrontPocket", bag, new Vector3(0,.21f,-.14f), new Vector3(.30f,.24f,.07f), "Dark");
        Box("HandleLeft", bag, new Vector3(-.07f,.57f,0), new Vector3(.025f,.08f,.03f), "Dark");
        Box("HandleRight", bag, new Vector3(.07f,.57f,0), new Vector3(.025f,.08f,.03f), "Dark");
        Box("HandleTop", bag, new Vector3(0,.61f,0), new Vector3(.16f,.025f,.03f), "Dark");
        var bagTarget = Group("BackpackTarget", Require("DistractionTargets"), bag.position + Vector3.up * .32f);

        var phone = Group("Phone", props, new Vector3(.48f,.853f,-2.47f));
        phone.localRotation = Quaternion.Euler(0,-15,0);
        Box("Body", phone, Vector3.zero, new Vector3(.12f,.025f,.23f), "Dark");
        Box("Screen", phone, new Vector3(0,.014f,0), new Vector3(.102f,.004f,.195f), "Teacher");
        Box("Notification", phone, new Vector3(0,.018f,.025f), new Vector3(.078f,.003f,.038f), "Paper");
        var phoneAudio = Source("PhoneVibration", phone, Clip("PhoneVibration"), .65f);
        phoneAudio.loop = true;
        AddPropMotion(phone, phoneAudio, 0);

        var focused = Require("PlaceholderArt/People/FocusedStudent");
        var sneezerObject = UnityEngine.Object.Instantiate(focused.gameObject, focused.parent);
        sneezerObject.name = "SneezingStudent";
        Undo.RegisterCreatedObjectUndo(sneezerObject, "Add sneezing classmate");
        sneezerObject.transform.localPosition = new Vector3(2.5f,0,-.65f);
        var sneezeTarget = Group("SneezeTarget", Require("DistractionTargets"), new Vector3(2.5f,1.3f,-.65f));
        var sneezeAudio = Source("Sneeze", sneezeTarget, Clip("Sneeze"), .76f);
        var sneezeMotion = new SerializedObject(sneezerObject.GetComponentInChildren<PlaceholderCharacterMotion>());
        sneezeMotion.FindProperty("role").enumValueIndex = 4;
        sneezeMotion.FindProperty("speech").objectReferenceValue = sneezeAudio;
        sneezeMotion.FindProperty("dialogue").objectReferenceValue = null;
        sneezeMotion.ApplyModifiedProperties();

        var clock = Group("Clock", props, new Vector3(-3.65f,2.8f,5.77f));
        var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rim.name = "Rim"; rim.transform.SetParent(clock,false);
        rim.transform.localRotation = Quaternion.Euler(90,0,0);
        rim.transform.localScale = new Vector3(.76f,.035f,.76f);
        rim.GetComponent<Renderer>().sharedMaterial = Mat("Dark");
        UnityEngine.Object.DestroyImmediate(rim.GetComponent<Collider>());
        var face = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        face.name = "Face"; face.transform.SetParent(clock,false);
        face.transform.localPosition = new Vector3(0,0,-.045f);
        face.transform.localRotation = Quaternion.Euler(90,0,0);
        face.transform.localScale = new Vector3(.68f,.015f,.68f);
        face.GetComponent<Renderer>().sharedMaterial = Mat("Paper");
        UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());
        for (int i=0; i<12; i++)
        {
            float angle = i*Mathf.PI/6;
            var tick = Box("Tick",clock,new Vector3(Mathf.Sin(angle)*.29f,Mathf.Cos(angle)*.29f,-.065f),new Vector3(.016f,.06f,.008f),"Dark");
            tick.localRotation = Quaternion.Euler(0,0,-i*30);
        }
        var hour = Box("HourHand",clock,new Vector3(-.045f,.055f,-.075f),new Vector3(.025f,.18f,.008f),"Dark");
        hour.localRotation = Quaternion.Euler(0,0,40);
        Box("MinuteHand",clock,new Vector3(.08f,0,-.083f),new Vector3(.20f,.018f,.008f),"Dark");
        var seconds = Group("SecondHand",clock,new Vector3(0,0,-.09f));
        Box("Hand",seconds,new Vector3(0,.12f,0),new Vector3(.01f,.25f,.008f),"Teacher");
        var clockAudio = Source("ClockTick",clock,Clip("ClockTick"),.6f);
        clockAudio.loop = true;
        AddPropMotion(seconds,clockAudio,1);

        var car = Require("PlaceholderArt/Outdoors/Car");
        var music = Source("CarMusic",car,Clip("CarMusic"),.60f);
        music.minDistance = 5;
        music.maxDistance = 25;
        var movingCar = UnityEngine.Object.FindFirstObjectByType<PassingCarStimulus>();
        var carSettings = new SerializedObject(movingCar);
        carSettings.FindProperty("travelSeconds").floatValue = 15;
        carSettings.ApplyModifiedProperties();

        var sessionData = new SerializedObject(session);
        var hud = sessionData.FindProperty("hud").objectReferenceValue as GameObject;
        var font = (sessionData.FindProperty("inputHint").objectReferenceValue as TMP_Text).font;
        var dialoguePanel = new GameObject("SpokenDialogue",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        Undo.RegisterCreatedObjectUndo(dialoguePanel,"Add spoken dialogue subtitles");
        dialoguePanel.transform.SetParent(hud.transform,false);
        var rect = dialoguePanel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.12f,.69f); rect.anchorMax = new Vector2(.88f,.69f);
        rect.sizeDelta = new Vector2(0,116);
        dialoguePanel.GetComponent<UnityEngine.UI.Image>().color = new Color(.97f,.96f,.91f,.97f);
        dialoguePanel.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        var textObject = new GameObject("Dialogue",typeof(RectTransform),typeof(TextMeshProUGUI));
        textObject.transform.SetParent(dialoguePanel.transform,false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = 27; text.enableAutoSizing = true; text.fontSizeMin = 22; text.fontSizeMax = 27;
        text.color = new Color(.1f,.19f,.21f); text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(22,10); text.rectTransform.offsetMax = new Vector2(-22,-10);
        dialoguePanel.SetActive(false);
        data.Update();
        data.FindProperty("innerVoice").objectReferenceValue = narrator;
        data.FindProperty("dialoguePanel").objectReferenceValue = dialoguePanel;
        data.FindProperty("dialogueText").objectReferenceValue = text;
        data.FindProperty("recoverySeconds").floatValue = 2;
        var events = data.FindProperty("distractions");
        events.ClearArray(); events.arraySize = 10;
        string[] names = { "Game conversation", "Backpack", "Phone notification", "Return to teacher 1", "Question and answer", "Sneeze", "Return to teacher 2", "Ticking clock", "Car music and humming", "Teacher announces test" };
        Transform[] targets = { talkingTarget,bagTarget,phone,teacherTarget,focusedTarget,sneezeTarget,teacherTarget,clock,Require("DistractionTargets/WindowTarget"),teacherTarget };
        AudioSource[] sounds = { chat,null,phoneAudio,null,null,sneezeAudio,null,clockAudio,music,null };
        float[] waits = { 7,3,3,4,5,3,4,3,3,3 };
        string[] thoughts = {
            "I forgot that was happening, I should maybe sign up for that!",
            "This pen is out of ink! maybe I should look for a different one inside my bag",
            "Oh shoot, I should respond to my mom i forgot about that early!",
            "I got distracted but i need to pay attention, I feel kinda lost!",
            "How does he have everything clear? I feel like i didn’t understand the first thing!",
            "Oh! Must be the weather, I think I should go get my flu shot soon.",
            "I need to get back on track, I’m feeling very lost on the lesson",
            "Clock seems to go super slow, I feel like class taking a lot of time",
            "So loud! But I really like this song!", "" };
        for (int i=0;i<10;i++)
        {
            var item = events.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("name").stringValue = names[i];
            item.FindPropertyRelative("target").objectReferenceValue = targets[i];
            item.FindPropertyRelative("sound").objectReferenceValue = sounds[i];
            item.FindPropertyRelative("innerThought").stringValue = thoughts[i];
            item.FindPropertyRelative("innerVoice").objectReferenceValue = i<9 ? Clip("Thought"+(i+1).ToString("00")) : null;
            item.FindPropertyRelative("hummingClip").objectReferenceValue = i==8 ? Clip("InnerHumming") : null;
            item.FindPropertyRelative("movingCar").objectReferenceValue = i==8 ? movingCar : null;
            item.FindPropertyRelative("delayBeforeCue").floatValue = waits[i];
            item.FindPropertyRelative("cueSeconds").floatValue = .8f;
            item.FindPropertyRelative("pullSeconds").floatValue = 4;
            item.FindPropertyRelative("lingerSeconds").floatValue = 2;
            item.FindPropertyRelative("maximumDegreesPerSecond").floatValue = 26;
            item.FindPropertyRelative("maximumPullAngle").floatValue = 90;
            item.FindPropertyRelative("guideVertically").boolValue = true;
            item.FindPropertyRelative("waitForStimulusSpeech").boolValue = i==0;
            item.FindPropertyRelative("innerThoughtSentenceStarts").ClearArray();
            item.FindPropertyRelative("beforeDialogue").ClearArray(); item.FindPropertyRelative("afterDialogue").ClearArray();
        }
        var before = events.GetArrayElementAtIndex(4).FindPropertyRelative("beforeDialogue");
        before.arraySize = 2;
        Line(before.GetArrayElementAtIndex(0),"Teacher","Does anyone have any questions so far?",teacherDialogue,Clip("TeacherQuestion"));
        Line(before.GetArrayElementAtIndex(1),"Student","No, everything’s clear.",studentDialogue,Clip("StudentAnswer"));
        var after = events.GetArrayElementAtIndex(9).FindPropertyRelative("afterDialogue");
        after.arraySize = 1;
        Line(after.GetArrayElementAtIndex(0),"Teacher","Ok guys, I hope you guys got all of this! Now is time to start your test!",teacherDialogue,Clip("TeacherEnding"));
        data.ApplyModifiedProperties();
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(8,PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = director.gameObject;
        Debug.Log("Ten-part sequence installed. Inner thoughts and spoken dialogue use separate voices and UI.");
    }

    private static void Line(SerializedProperty item,string speaker,string text,AudioSource source,AudioClip clip)
    { item.FindPropertyRelative("speaker").stringValue=speaker; item.FindPropertyRelative("text").stringValue=text; item.FindPropertyRelative("source").objectReferenceValue=source; item.FindPropertyRelative("clip").objectReferenceValue=clip; }
    private static Transform Require(string path) => GameObject.Find(path)?.transform ?? throw new InvalidOperationException("Missing " + path);
    private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder+name+".wav") ?? throw new InvalidOperationException("Missing audio: " + name);
    private static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/"+name+".mat");
    private static Transform Group(string name,Transform parent,Vector3 position)
    { var go=new GameObject(name); Undo.RegisterCreatedObjectUndo(go,"Add sequence prop"); go.transform.SetParent(parent,false); go.transform.localPosition=position; return go.transform; }
    private static Transform Box(string name,Transform parent,Vector3 position,Vector3 scale,string material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
        go.transform.localPosition=position; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=Mat(material);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); return go.transform;
    }
    private static AudioSource Source(string name,Transform parent,AudioClip clip,float volume,bool spatial=true)
    {
        var go=new GameObject(name,typeof(AudioSource)); Undo.RegisterCreatedObjectUndo(go,"Add sequence audio"); go.transform.SetParent(parent,false);
        var source=go.GetComponent<AudioSource>(); source.clip=clip; source.playOnAwake=false; source.volume=volume;
        source.spatialBlend=spatial?1:0; source.dopplerLevel=0; source.rolloffMode=AudioRolloffMode.Linear; source.minDistance=2; source.maxDistance=18; return source;
    }
    private static void BindMotion(Transform person,string field,AudioSource audio)
    { var data=new SerializedObject(person.GetComponentInChildren<PlaceholderCharacterMotion>()); data.FindProperty(field).objectReferenceValue=audio; data.ApplyModifiedProperties(); }
    private static void AddPropMotion(Transform target,AudioSource audio,int kind)
    { var data=new SerializedObject(Undo.AddComponent<ClassroomPropMotion>(target.gameObject)); data.FindProperty("kind").enumValueIndex=kind; data.FindProperty("session").objectReferenceValue=session; data.FindProperty("sound").objectReferenceValue=audio; data.ApplyModifiedProperties(); }
}
