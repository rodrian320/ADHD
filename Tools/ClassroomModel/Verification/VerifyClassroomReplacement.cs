using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using ClassroomPrototype;
public static class VerifyClassroomReplacement {
static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
static async Task Until(Func<bool> ready){float end=Time.realtimeSinceStartup+15;while(!ready()&&Time.realtimeSinceStartup<end)await Task.Delay(50);Check(ready(),"Transition timeout");}
public static async Task<string> Run(){
Check(Application.isPlaying,"Play required");
var flow=Find<ExperienceFlowController>();var session=Find<PrototypeSession>();var view=Find<ExperienceModeController>();var p=Find<ClassroomPerspectiveController>();var writing=Find<DeskWritingInteraction>();
flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
await Until(()=>writing.Available);
Check(Vector3.Distance(view.ViewCamera.transform.position,p.StudentSeat.position)<.01f,"Student camera misaligned");
var env=GameObject.Find("ClassroomEnvironment");
Check(env.GetComponentsInChildren<Collider>(true).Length==0,"Environment collision added");
var desk=writing.transform.Find("Top").GetComponent<Collider>().bounds;
Check(desk.Contains(new Vector3(writing.PaperCenter.x,desk.center.y,writing.PaperCenter.z)),"Paper outside desktop");
Check(desk.Contains(new Vector3(writing.Pencil.position.x,desk.center.y,writing.Pencil.position.z)),"Pencil outside desktop");
var car=Find<PassingCarStimulus>();car.Play();await Task.Delay(500);Check(car.Elapsed>.1f&&car.IsMoving,"Car no longer moves");car.Stop();
flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
await Until(()=>p.IsTeacherView&&!p.IsTransitioning&&!session.IsTransitioning);
Check(p.Aaron.activeInHierarchy,"Aaron hidden in teacher view");
var head=p.Aaron.GetComponentsInChildren<Renderer>().First(r=>r.name=="Head");
Vector3 face=view.ViewCamera.WorldToViewportPoint(head.bounds.center);
float distance=Vector3.Distance(head.bounds.center,view.ViewCamera.transform.position);
Check(face.z>0&&face.x>.1f&&face.x<.9f&&face.y>.15f&&face.y<.9f,"Aaron outside teacher view "+face);
Check(distance>1.5f&&distance<3.2f,"Conversation distance invalid "+distance);
Check(!writing.Available&&!writing.IsHeld,"Writing remained active in dialogue");
flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
await Until(()=>writing.Available);
Check(!p.IsTeacherView,"Did not return to student seat");
return "PASS: student seat, paper/pen containment, no environmental colliders, moving car, teacher dialogue view, Aaron visibility/distance ("+distance.ToString("F2")+" m), writing gating, return to classroom.";
}}
