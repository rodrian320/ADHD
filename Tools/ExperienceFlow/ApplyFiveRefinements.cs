using System;
using System.IO;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ApplyFiveRefinements
{
    static Transform Find(string path) => GameObject.Find(path)?.transform ?? throw new Exception("Missing " + path);
    static void Move(string path, Vector3 p)
    { var t = Find(path); Undo.RecordObject(t, "Refine classroom layout"); t.position = p; }
    public static object Install()
    {
        if (Application.isPlaying) throw new Exception("Stop Play first");
        const string output = "Builds/Verification/FiveRefinements/";
        Directory.CreateDirectory(output);
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        // Preserve the user's currently open scene, including edits made since the previous turn.
        if (!File.Exists(output + "Before.unity"))
        {
            EditorSceneManager.SaveScene(scene);
            File.Copy(scene.path, output + "Before.unity");
            File.Copy("Assets/Resources/ExperienceFlow.asset", output + "BeforeFlow.asset");
        }
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var definition = flow.Definition;
        Undo.RecordObject(definition, "Extend memory caption");
        var memory = definition.Get(ExperienceFlowController.FlowStage.ClassroomMemory);
        memory.autoAdvanceSeconds = 3.2f; memory.captionFadeSeconds = .45f;
        EditorUtility.SetDirty(definition);
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var data = new SerializedObject(director);
        data.FindProperty("recoverySeconds").floatValue = .25f;
        var events = data.FindProperty("distractions");
        events.GetArrayElementAtIndex(9).FindPropertyRelative("endFocusSeconds").floatValue = 1.25f;
        data.ApplyModifiedProperties();

        string furniture = "PlaceholderArt/Furniture/", people = "PlaceholderArt/People/";
        // Retain Aaron's desk, props and both player-seat anchors. All desks/chairs move as units.
        string[,] desks = { {"Desk_0_0","Desk_1_1","Desk_3_2"}, {"Desk_1_0","Desk_0_1","Desk_1_2"},
            {"Desk_2_0","Desk_2_1","Desk_2_2"}, {"Desk_3_0","Desk_3_1","Desk_0_2"} };
        string[,] students = { {"FrontLeftStudent","FrontCenterStudent","BackStudent2"}, {"MiddleLeftStudent",null,"MiddleRightStudent"},
            {"TalkingStudent","TalkingFriend","FocusedStudent"}, {"BackStudent0","BackStudent1","SneezingStudent"} };
        for (int row = 0; row < 4; row++) for (int col = 0; col < 3; col++)
        {
            var p = new Vector3((col - 1) * 2.5f, 0, -.25f + (row - 1) * 1.8f);
            Move(furniture + desks[row,col], p);
            if (students[row,col] != null) Move(people + students[row,col], p + Vector3.back * .6f);
        }
        Move(furniture + "TeacherDesk", new Vector3(0,0,4.6f));
        var teacherDesk = Find(furniture + "TeacherDesk");
        teacherDesk.rotation = Quaternion.Euler(0,180,0);
        Move(people + "Teacher", new Vector3(.9f,0,5.15f));
        Move("DistractionTargets/TeacherTarget", new Vector3(.9f,1.6f,5.15f));
        Move("DistractionTargets/TalkingTarget", new Vector3(-1.25f,1.3f,.95f));
        Move("DistractionTargets/FocusedTarget", new Vector3(2.5f,1.3f,.95f));
        Move("DistractionTargets/SneezeTarget", new Vector3(2.5f,1.3f,2.75f));
        var lecture = (AudioSource)data.FindProperty("teacherInstruction").objectReferenceValue;
        Undo.RecordObject(lecture.transform, "Align teacher audio");
        lecture.transform.position = Find("DistractionTargets/TeacherTarget").position;
        // Event sources may be independent objects rather than children of their attention target.
        foreach (int i in new[] {0,5})
        {
            var item=events.GetArrayElementAtIndex(i);
            var sound=item.FindPropertyRelative("sound").objectReferenceValue as AudioSource;
            var target=item.FindPropertyRelative("target").objectReferenceValue as Transform;
            if(sound!=null) { Undo.RecordObject(sound.transform,"Align student audio"); sound.transform.position=target.position; }
        }
        var question=events.GetArrayElementAtIndex(4).FindPropertyRelative("beforeDialogue");
        for(int i=0;i<question.arraySize;i++)
        {
            var source=question.GetArrayElementAtIndex(i).FindPropertyRelative("source").objectReferenceValue as AudioSource;
            if(source!=null) { Undo.RecordObject(source.transform,"Align dialogue source"); source.transform.position=Find("DistractionTargets/"+(i==0?"TeacherTarget":"FocusedTarget")).position; }
        }
        foreach (string name in new[] {"TalkingStudent","TalkingFriend"})
        {
            var person=Find(people+name);
            Undo.RecordObject(person,"Seat student facing teacher"); person.localRotation=Quaternion.Euler(0,180,0);
            var motion=person.GetComponentInChildren<PlaceholderCharacterMotion>();
            var motionData=new SerializedObject(motion);
            motionData.FindProperty("seatedFacingRoot").objectReferenceValue=person;
            motionData.FindProperty("conversationYaw").floatValue=name=="TalkingStudent"?270:90;
            motionData.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return new {captionSeconds=memory.autoAdvanceSeconds, closingBeat=1.25f, recovery=.25f, columns=3, rows=4, columnSpacing=2.5f,rowSpacing=1.8f};
    }
}
