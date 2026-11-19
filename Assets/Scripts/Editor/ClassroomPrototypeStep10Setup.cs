using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep10Setup
{
    [MenuItem("Prototype/10 Middle seat and faster turns")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var data = new SerializedObject(director);
        var events = data.FindProperty("distractions");
        if (events.arraySize != 10) throw new InvalidOperationException("Install the ten-part sequence first.");
        Transform room = Require("PlaceholderArt/Room"), furniture = Require("PlaceholderArt/Furniture"), people = Require("PlaceholderArt/People");
        for (int i=0;i<events.arraySize;i++)
        {
            var item=events.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("maximumDegreesPerSecond").floatValue=120;
            item.FindPropertyRelative("maximumPullAngle").floatValue=180;
            item.FindPropertyRelative("pullSeconds").floatValue=2.5f;
        }
        data.ApplyModifiedProperties();

        // Extend the back of the room while preserving the front wall and window view.
        Depth(room.Find("Floor"),-1,14.2f); Depth(room.Find("Ceiling"),-1,14.2f);
        foreach(string name in new[]{"LeftWall","LeftTrim","WindowSillWall","WindowHeaderWall"}) Depth(room.Find(name),-1,14);
        Depth(room.Find("WindowBackWall"),-4.5f,7);
        SetZ(room.Find("BackWall"),-8); SetZ(room.Find("Door"),-7.86f); SetZ(room.Find("DoorWindow"),-7.79f);

        var playerDesk=furniture.Find("Desk_0_1");
        Vector3 delta=new Vector3(0,0,-.25f-playerDesk.position.z);
        Move(Require("StudentSeat"), Require("StudentSeat").position+delta);
        foreach(string path in new[]{"PlaceholderArt/SequenceProps/Phone","PlaceholderArt/SequenceProps/Backpack","DistractionTargets/BackpackTarget"})
        { var t=Require(path); Move(t,t.position+delta); }
        for(int col=0;col<3;col++)
        {
            Move(furniture.Find("Desk_0_"+col),new Vector3((col-1)*2.5f,0,col==1?-.25f:-2.65f));
            Move(furniture.Find("Desk_1_"+col),new Vector3((col-1)*2.5f,0,col==1?-2.65f:-.25f));
            Move(furniture.Find("Desk_2_"+col),new Vector3((col-1)*2.5f,0,2.15f));
            var backDesk=furniture.Find("Desk_3_"+col);
            if(backDesk==null)
            {
                var obj=UnityEngine.Object.Instantiate(furniture.Find("Desk_2_0").gameObject,furniture);
                obj.name="Desk_3_"+col; Undo.RegisterCreatedObjectUndo(obj,"Add back row"); backDesk=obj.transform;
            }
            Move(backDesk,new Vector3((col-1)*2.5f,0,-5.05f));
        }
        Person(people.Find("TalkingStudent"),new Vector3(-2.5f,0,-3.25f),270);
        Person(people.Find("TalkingFriend"),new Vector3(0,0,-3.25f),90);
        Person(people.Find("SneezingStudent"),new Vector3(2.5f,0,-3.25f),180);
        Person(people.Find("FocusedStudent"),new Vector3(2.5f,0,1.55f),180);
        Move(Require("DistractionTargets/TalkingTarget"),new Vector3(-1.25f,1.3f,-3.25f));
        Move(Require("DistractionTargets/SneezeTarget"),new Vector3(2.5f,1.3f,-3.25f));
        Move(Require("DistractionTargets/FocusedTarget"),new Vector3(2.5f,1.3f,1.55f));
        Quiet(people,"FrontLeftStudent",new Vector3(-2.5f,0,1.55f),0);
        Quiet(people,"FrontCenterStudent",new Vector3(0,0,1.55f),1);
        Quiet(people,"MiddleLeftStudent",new Vector3(-2.5f,0,-.85f),2);
        Quiet(people,"MiddleRightStudent",new Vector3(2.5f,0,-.85f),3);
        for(int col=0;col<3;col++) Quiet(people,"BackStudent"+col,new Vector3((col-1)*2.5f,0,-5.65f),4+col);
        PlayerSettings.Android.bundleVersionCode=Mathf.Max(10,PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
        Selection.activeGameObject=Require("StudentSeat").gameObject;
    }

    private static void Quiet(Transform people,string name,Vector3 position,int index)
    {
        var person=people.Find(name);
        if(person==null)
        {
            var obj=UnityEngine.Object.Instantiate(people.Find("FocusedStudent").gameObject,people);
            obj.name=name; Undo.RegisterCreatedObjectUndo(obj,"Add seated classmate"); person=obj.transform;
        }
        Person(person,position,180);
        var motion=new SerializedObject(person.GetComponentInChildren<PlaceholderCharacterMotion>());
        motion.FindProperty("role").enumValueIndex=5;
        foreach(string field in new[]{"speech","greeting","dialogue"}) motion.FindProperty(field).objectReferenceValue=null;
        motion.FindProperty("phaseOffset").floatValue=index*1.37f;
        motion.ApplyModifiedProperties();
    }
    private static Transform Require(string path) => GameObject.Find(path)?.transform ?? throw new InvalidOperationException("Missing "+path);
    private static void Move(Transform t,Vector3 position) { Undo.RecordObject(t,"Arrange classroom"); t.position=position; }
    private static void SetZ(Transform t,float z) { var p=t.position; p.z=z; Move(t,p); }
    private static void Depth(Transform t,float z,float depth) { SetZ(t,z); var s=t.localScale; s.z=depth; t.localScale=s; }
    private static void Person(Transform t,Vector3 position,float yaw) { Move(t,position); t.rotation=Quaternion.Euler(0,yaw,0); }
}
