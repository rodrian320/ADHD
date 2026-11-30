if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play first.");
var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var dir="Assets/Art/Models/ClassroomRuntime";
if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets/Art/Models","ClassroomRuntime");
var scenePath="Assets/Scenes/ClassroomModelPreview.unity";
if(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath))throw new System.InvalidOperationException("Preview already exists.");
var preview=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
var root=new GameObject("ClassroomModel");
var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/classroom textured/classroom textured/classroom textured.fbx"),preview);
model.transform.SetParent(root.transform,false);
var desktop=model.GetComponentsInChildren<Renderer>(true).First(r=>r.name=="polySurface20");
float scale=.75f/desktop.bounds.max.y;
model.transform.localScale=Vector3.one*scale;
var deskBounds=desktop.bounds;
model.transform.position=new Vector3(-deskBounds.center.x,0,-.25f-deskBounds.center.z);
var materialCopies=new System.Collections.Generic.Dictionary<Material,Material>();
foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
var mats=r.sharedMaterials;
for(int i=0;i<mats.Length;i++){
var source=mats[i];if(!source)continue;
if(!materialCopies.TryGetValue(source,out var copy)){
copy=new Material(source);copy.name=source.name;
if(copy.HasProperty("_SPECULAR_ROUGHNESS_MAP") && copy.HasProperty("_BASE_COLOR_MAP")){
var color=copy.GetTexture("_BASE_COLOR_MAP");
if(color){
var basePath=AssetDatabase.GetAssetPath(color);
var roughPath=basePath.Replace("-Color.png","-Roughness.png").Replace("-Color_sRGB.png","-Roughness.png");
var rough=AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
// Map existing supplied roughness, without changing shared source importer settings.
if(rough && roughPath!=basePath)copy.SetTexture("_SPECULAR_ROUGHNESS_MAP",rough);
}
}
AssetDatabase.CreateAsset(copy,dir+"/"+copy.name+".mat");materialCopies[source]=copy;
}
mats[i]=copy;
}
r.sharedMaterials=mats;
}
PrefabUtility.SaveAsPrefabAsset(root,dir+"/ClassroomModel.prefab");
var camGo=new GameObject("SeatedPreviewCamera",typeof(Camera));
var cam=camGo.GetComponent<Camera>();
cam.transform.position=new Vector3(0,1.22f,-1.15f);cam.transform.rotation=Quaternion.identity;cam.fieldOfView=75;cam.nearClipPlane=.05f;cam.farClipPlane=100;
cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.65f,.75f,.85f);
var sun=new GameObject("PreviewDaylight",typeof(Light)).GetComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.transform.rotation=Quaternion.Euler(45,-30,0);
var fill=new GameObject("PreviewFill",typeof(Light)).GetComponent<Light>();fill.type=LightType.Point;fill.intensity=8;fill.range=20;fill.transform.position=new Vector3(0,3,0);
RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(preview,scenePath);
AssetDatabase.SaveAssets();
var renderTarget=new RenderTexture(1200,800,24);var previous=RenderTexture.active;
cam.scene=preview;cam.targetTexture=renderTarget;cam.Render();RenderTexture.active=renderTarget;
var tex=new Texture2D(1200,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1200,800),0,0);tex.Apply();
System.IO.File.WriteAllBytes("E:/Unity Projects/ADHD/Tools/ClassroomModel/seated-preview.png",tex.EncodeToPNG());
RenderTexture.active=previous;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(renderTarget);
UnityEditor.SceneManagement.EditorSceneManager.CloseScene(preview,true);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
return "Preview created. Scale="+scale+" materials="+materialCopies.Count+" environmental colliders=0. Main scene unchanged.";
