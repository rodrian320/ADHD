if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode first.");
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new System.InvalidOperationException("Wrong scene.");
var motion=UnityEngine.Object.FindFirstObjectByType<ClassroomPrototype.PassingCarStimulus>(FindObjectsInactive.Include);
var car=(Transform)new SerializedObject(motion).FindProperty("car").objectReferenceValue;
if(car.Find("CarModel"))throw new System.InvalidOperationException("Car model already installed.");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"E:/Unity Projects/ADHD/Tools/CarModel/Backup/ClassroomPrototype.before-car.unity",true);
Undo.IncrementCurrentGroup();
int group=Undo.GetCurrentGroup();
Undo.SetCurrentGroupName("Replace placeholder car");
var oldRenderers=car.GetComponentsInChildren<Renderer>(true);
var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/car.fbx"),scene);
Undo.RegisterCreatedObjectUndo(model,"Install car");
model.name="CarModel";
model.transform.SetParent(car,false);
model.transform.localPosition=Vector3.zero;
model.transform.localRotation=Quaternion.identity;
model.transform.localScale=Vector3.one;
var renderer=model.GetComponentInChildren<Renderer>();
var bounds=renderer.bounds;
float scale=4.2f/bounds.size.z;
model.transform.localScale*=scale;
bounds=renderer.bounds;
model.transform.position+=new Vector3(car.position.x-bounds.center.x,car.position.y-bounds.min.y,car.position.z-bounds.center.z);
foreach(var r in oldRenderers){Undo.RecordObject(r,"Hide placeholder car");r.enabled=false;}
foreach(var visual in UnityEngine.Object.FindObjectsByType<ClassroomPrototype.AttentionTargetVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
var data=new SerializedObject(visual);var array=data.FindProperty("renderers");
bool usesOld=false;for(int i=0;i<array.arraySize;i++)if(oldRenderers.Contains(array.GetArrayElementAtIndex(i).objectReferenceValue as Renderer))usesOld=true;
if(!usesOld)continue;
array.arraySize=1;array.GetArrayElementAtIndex(0).objectReferenceValue=renderer;data.ApplyModifiedProperties();
}
Undo.CollapseUndoOperations(group);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Installed car, world bounds="+renderer.bounds+", materials="+renderer.sharedMaterials.Length+", motion/audio preserved.";
