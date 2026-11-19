using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeClockSetup
{
    [MenuItem("Prototype/Refine clock motion and sound")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var clock = GameObject.Find("PlaceholderArt/SequenceProps/Clock");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        if (clock == null || session == null || director == null)
            throw new InvalidOperationException("Install the classroom clock first.");
        var sound = clock.transform.Find("ClockTick").GetComponent<AudioSource>();
        var data = new SerializedObject(director);
        var events = data.FindProperty("distractions");
        if (events.arraySize != 10 || events.GetArrayElementAtIndex(7).FindPropertyRelative("sound").objectReferenceValue != sound)
            throw new InvalidOperationException("Expected the clock as the eighth event.");
        var item = events.GetArrayElementAtIndex(7);
        item.FindPropertyRelative("continuousAmbient").boolValue = true;
        item.FindPropertyRelative("ambientVolume").floatValue = .01f;
        item.FindPropertyRelative("focusedVolume").floatValue = .8f;
        item.FindPropertyRelative("soundFadeSeconds").floatValue = .8f;
        data.ApplyModifiedProperties();
        Undo.RecordObject(sound,"Make clock audible during focus");
        sound.playOnAwake = false; sound.loop = true; sound.volume = .01f;
        // Preserve spatial direction without losing the focused tick to distance attenuation.
        sound.spatialBlend = 1; sound.minDistance = 10; sound.maxDistance = 25;
        Motion(clock.transform.Find("SecondHand"), session, sound, 6, true);
        Motion(Pivot(clock.transform,"MinuteHand", "MinutePivot"), session, sound, .1f, false);
        Motion(Pivot(clock.transform,"HourHand", "HourPivot"), session, sound, 1f/120, false);
        var secondMesh = clock.transform.Find("SecondHand/Hand");
        Undo.RecordObject(secondMesh,"Improve second hand visibility");
        var scale = secondMesh.localScale; scale.x = .018f; secondMesh.localScale = scale;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = clock;
    }

    private static Transform Pivot(Transform clock, string handName, string pivotName)
    {
        var pivot = clock.Find(pivotName);
        if (pivot != null) return pivot;
        var hand = clock.Find(handName);
        var obj = new GameObject(pivotName);
        Undo.RegisterCreatedObjectUndo(obj,"Add clock hand pivot");
        pivot = obj.transform;
        pivot.SetParent(clock,false);
        pivot.localPosition = new Vector3(0,0,hand.localPosition.z);
        Undo.SetTransformParent(hand,pivot,"Center clock hand rotation");
        return pivot;
    }

    private static void Motion(Transform hand, PrototypeSession session, AudioSource sound, float speed, bool ticking)
    {
        var motion = hand.GetComponent<ClassroomPropMotion>();
        if (motion == null) motion = Undo.AddComponent<ClassroomPropMotion>(hand.gameObject);
        var data = new SerializedObject(motion);
        data.FindProperty("kind").enumValueIndex = 1;
        data.FindProperty("session").objectReferenceValue = session;
        data.FindProperty("sound").objectReferenceValue = sound;
        data.FindProperty("clockDegreesPerSecond").floatValue = speed;
        data.FindProperty("tickingHand").boolValue = ticking;
        data.ApplyModifiedProperties();
    }
}
