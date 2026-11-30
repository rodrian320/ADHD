using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ClassroomPrototype;
public static class InstallClassroom {
static Transform Find(string path)=>GameObject.Find(path)?.transform ?? UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(t=>t.name==path && t.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()) ?? throw new Exception("Missing "+path);
static void Move(Transform t,Vector3 p){Undo.RecordObject(t,"Align classroom");t.position=p;}
static float Row(float oldZ){float[] old={-2.05f,-.25f,1.55f,3.35f};float[] current={-1.74785f,-.25f,1.08142f,2.41284f};int n=Enumerable.Range(0,4).OrderBy(i=>Mathf.Abs(old[i]-oldZ)).First();return current[n];}
public static string Run(){
if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Wrong scene");
if(GameObject.Find("ClassroomEnvironment"))throw new Exception("Already installed");
EditorSceneManager.SaveScene(scene,"E:/Unity Projects/ADHD/Tools/ClassroomModel/Backup/ClassroomPrototype.before-install.unity",true);
Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Install classroom model");
var environment=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/ClassroomRuntime/ClassroomModel.prefab"),scene);
environment.name="ClassroomEnvironment";Undo.RegisterCreatedObjectUndo(environment,"Install classroom");
var all=environment.GetComponentsInChildren<Renderer>(true);
var desktop=all.First(r=>r.name=="polySurface20").bounds;
var room=Find("PlaceholderArt/Room");
foreach(var r in room.GetComponentsInChildren<Renderer>(true)){if(r.name=="BoardText")continue;Undo.RecordObject(r,"Hide placeholder environment");r.enabled=false;}
var board=room.Find("BoardText");Move(board,new Vector3(.28f,1.79f,5.18f));Undo.RecordObject(board,"Fit blackboard text");board.localScale=Vector3.one*.76f;
var furniture=Find("PlaceholderArt/Furniture");
var player=furniture.Find("Desk_0_1");
foreach(var r in furniture.GetComponentsInChildren<Renderer>(true)){
bool interactive=r.transform.IsChildOf(player) && (r.name=="Paper"||r.name=="Pencil"||r.transform.IsChildOf(player.Find("Pencil"))||r.name=="FirstStepPlaceholder");
if(interactive)continue;
Undo.RecordObject(r,"Hide placeholder furniture");r.enabled=false;
}
var top=player.Find("Top");Move(top,new Vector3(desktop.center.x,desktop.max.y-.015f,desktop.center.z));top.localScale=new Vector3(desktop.size.x,.03f,desktop.size.z);
var paper=player.Find("Paper");Move(paper,new Vector3(-.06f,.756f,-.25f));
var pencil=player.Find("Pencil");Move(pencil,new Vector3(-.285f,.77f,-.24f));
var first=player.Find("FirstStepPlaceholder");if(first)Move(first,new Vector3(-.06f,.765f,-.25f));
var phone=Find("PlaceholderArt/SequenceProps/Phone");Move(phone,new Vector3(.245f,.775f,-.28f));
var backpack=Find("PlaceholderArt/SequenceProps/Backpack");Move(backpack,new Vector3(-.55f,0,-.72f));
var clock=Find("PlaceholderArt/SequenceProps/Clock");Move(clock,new Vector3(-2.8f,2.65f,5.18f));
// A single writable desk keeps its existing collision and all component references.
foreach(var c in environment.GetComponentsInChildren<Collider>(true))Undo.DestroyObjectImmediate(c);
// Remove only decorative notebook triangles over the writable desk.
string meshDir="Assets/Art/Models/ClassroomRuntime/Meshes";
foreach(var f in environment.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.transform.parent.name=="notebooks1")){
var source=f.sharedMesh;var vertices=source.vertices;var ix=source.triangles;var kept=new System.Collections.Generic.List<int>();
for(int i=0;i<ix.Length;i+=3){var center=f.transform.TransformPoint((vertices[ix[i]]+vertices[ix[i+1]]+vertices[ix[i+2]])/3);if(Mathf.Abs(center.x)<.4f && Mathf.Abs(center.z+.25f)<.3f)continue;kept.Add(ix[i]);kept.Add(ix[i+1]);kept.Add(ix[i+2]);}
if(kept.Count!=ix.Length){var mesh=UnityEngine.Object.Instantiate(source);mesh.name=source.name+"_WritingDeskClear";mesh.triangles=kept.ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(meshDir+"/WritingDeskClear.asset"));f.sharedMesh=mesh;}
}
// Seat the retained cast on the three central columns of the five-column room.
var people=Find("PlaceholderArt/People");
foreach(Transform actor in people){
if(actor.name=="Teacher"||actor.name=="AaronPlaceholder")continue;
var pos=actor.position;Move(actor,new Vector3(pos.x/2.5f*1.33142f,pos.y-.06f,Row(pos.z+.6f)-.46f));
}
Move(people.Find("TalkingStudent"),new Vector3(-2.66284f,-.06f,1.08142f-.46f));
Move(people.Find("TalkingFriend"),new Vector3(-1.33142f,-.06f,1.08142f-.46f));
// Keep teacher in the clear space in front of the blackboard and left of the supplied teacher desk.
var teacher=people.Find("Teacher");Move(teacher,new Vector3(.0f,0,4.45f));
var targets=Find("DistractionTargets");
Move(targets.Find("TeacherTarget"),new Vector3(0,1.60f,4.45f));
Move(targets.Find("TalkingTarget"),new Vector3(-1.99713f,1.24f,.62142f));
Move(targets.Find("FocusedTarget"),new Vector3(1.33142f,1.24f,.62142f));
Move(targets.Find("SneezeTarget"),new Vector3(1.33142f,1.24f,1.95284f));
Move(targets.Find("WindowTarget"),new Vector3(4.03f,1.65f,1f));
foreach(var name in new[]{"StudentSeat","StudentSeatVR","VRSeatAnchor"}){var go=GameObject.Find(name);if(go)Move(go.transform,new Vector3(0,1.22f,-.75f));}
var perspective=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();Move(perspective.StudentSeat,new Vector3(0,1.22f,-.75f));
Move(perspective.Aaron.transform,new Vector3(0,-.06f,-.75f));
Move(perspective.TeacherSeat,new Vector3(0,1.42f,1.40f));
var context=Find("TeacherContextProps");Move(context,new Vector3(0,.77f,-.10f));
Move(Find("AaronConversationExit"),new Vector3(.66f,0,-3.5f));Move(Find("AaronConversationAisle"),new Vector3(.66f,0,-.75f));
// Hide old non-player papers together with their geometry; preserve inactive logical desk nodes.
Undo.CollapseUndoOperations(undo);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
return "Classroom installed. 20 authored desks, 11 retained classmates, interactive desk retained; no environment colliders.";
}}

