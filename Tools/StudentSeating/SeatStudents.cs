using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;
public static class SeatStudents {
 static GameObject Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);Undo.RegisterCreatedObjectUndo(go,"Create seated limb");go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;}
 static void Seat(Transform actor,Vector3 desk){
 var visual=actor.Find("PlaceholderVisual");if(visual.Find("SeatedLegs")!=null)throw new Exception("Already seated: "+actor.name);
 Undo.RecordObject(actor,"Align student with chair");actor.position=new Vector3(desk.x,actor.position.y,desk.z-.40f);
 var body=visual.Find("UpperBodyPivot");Undo.RecordObject(body,"Lower student into seated pose");body.position+=Vector3.down*.20f;
 var torso=body.Find("Torso");Undo.RecordObject(torso,"Fit seated torso");var scale=torso.localScale;scale.y=.20f;torso.localScale=scale;
 var legs=visual.Cast<Transform>().Where(t=>t.name=="Leg").ToArray();if(legs.Length!=2)throw new Exception("Expected two legs");var material=legs[0].GetComponent<Renderer>().sharedMaterial;
 foreach(var leg in legs){Undo.RecordObject(leg.gameObject,"Hide straight legs");leg.gameObject.SetActive(false);}
 var group=new GameObject("SeatedLegs");Undo.RegisterCreatedObjectUndo(group,"Create bent legs");group.transform.SetParent(visual,false);
 foreach(float x in new[]{-.13f,.13f}){
 var hip=actor.InverseTransformPoint(new Vector3(desk.x+x,.49f,desk.z-.4f));
 Box("Thigh",group.transform,hip+new Vector3(0,0,-.14f),new Vector3(.17f,.12f,.28f),material);
 var shin=actor.InverseTransformPoint(new Vector3(desk.x+x,.28f,desk.z-.12f));Box("Shin",group.transform,shin,new Vector3(.15f,.42f,.16f),material);
 var foot=actor.InverseTransformPoint(new Vector3(desk.x+x,.04f,desk.z-.06f));Box("Shoe",group.transform,foot,new Vector3(.17f,.07f,.26f),material);
 }
 foreach(var name in new[]{"LeftShoulder","RightShoulder"}){var shoulder=body.Find(name);var arm=shoulder.Find("Arm");Undo.RecordObject(arm,"Bend seated arm");arm.localPosition=new Vector3(0,-.105f,0);arm.localScale=new Vector3(.13f,.21f,.14f);Box("Forearm",shoulder,new Vector3(0,-.21f,-.11f),new Vector3(.12f,.12f,.22f),arm.GetComponent<Renderer>().sharedMaterial);}
 }
 public static object Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Stop play");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var backup="Library/StudentSeatingBackup/"+DateTime.Now.ToString("yyyyMMdd_HHmmss");System.IO.Directory.CreateDirectory(backup);EditorSceneManager.SaveScene(scene,backup+"/Before.unity",true);
 var people=GameObject.Find("PlaceholderArt/People").transform;var students=people.Cast<Transform>().Where(t=>t.name!="Teacher"&&t.name!="AaronPlaceholder").ToArray();
 var desks=GameObject.Find("ClassroomEnvironment").GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&r.transform.parent.name=="desks"&&r.bounds.size.y<.06f&&r.bounds.size.x>.5f&&r.bounds.size.x<1).Select(r=>r.bounds.center).OrderBy(p=>p.z).ThenBy(p=>p.x).ToArray();
 if(desks.Length!=20||students.Length!=11)throw new Exception("Unexpected seat or student count");
 var assigned=new HashSet<int>();int player=Enumerable.Range(0,desks.Length).OrderBy(i=>Vector2.Distance(new Vector2(desks[i].x,desks[i].z),new Vector2(0,-.25f))).First();assigned.Add(player);
 var newStudents=new List<GameObject>();var source=people.Find("BackStudent2").gameObject;
 // Clone the untouched prototype before altering its geometry.
 var prototypes=new List<GameObject>();for(int i=0;i<8;i++){var clone=UnityEngine.Object.Instantiate(source,people);clone.name="BackgroundStudent"+(i+1).ToString("00");Undo.RegisterCreatedObjectUndo(clone,"Fill classroom seat");foreach(var motion in clone.GetComponentsInChildren<PlaceholderCharacterMotion>(true))Undo.DestroyObjectImmediate(motion);prototypes.Add(clone);}
 foreach(var student in students){int seat=Enumerable.Range(0,desks.Length).Where(i=>!assigned.Contains(i)).OrderBy(i=>(new Vector2(student.position.x,student.position.z+.46f)-new Vector2(desks[i].x,desks[i].z)).sqrMagnitude).First();assigned.Add(seat);Seat(student,desks[seat]);}
 int next=0;foreach(int seat in Enumerable.Range(0,desks.Length).Where(i=>!assigned.Contains(i)).ToArray()){var clone=prototypes[next++];Seat(clone.transform,desks[seat]);newStudents.Add(clone);assigned.Add(seat);}
 var perspective=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();var so=new SerializedObject(perspective);var hidden=so.FindProperty("meetingHiddenObjects");foreach(var clone in newStudents){int index=hidden.arraySize;hidden.InsertArrayElementAtIndex(index);hidden.GetArrayElementAtIndex(index).objectReferenceValue=clone;}so.ApplyModifiedProperties();
 foreach(var name in new[]{"TalkingTarget","FocusedTarget","SneezeTarget"}){var target=GameObject.Find("DistractionTargets/"+name);if(target){Undo.RecordObject(target.transform,"Align attention target to seated student");target.transform.position+=new Vector3(0,-.20f,.06f);}}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 return new{backup,existing=students.Length,added=newStudents.Count,studentTotal=students.Length+newStudents.Count,totalDesks=desks.Length,reservedPlayerDesk=player};
 }
}
