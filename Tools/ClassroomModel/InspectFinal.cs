var sb=new System.Text.StringBuilder();
foreach(Transform t in GameObject.Find("PlaceholderArt/Room").transform)sb.AppendLine(t.name+" pos="+t.position+" size="+t.localScale);
var env=GameObject.Find("ClassroomEnvironment");
foreach(var r in env.GetComponentsInChildren<Renderer>(true))if(r.sharedMaterials.Any(m=>m.name=="openPBR_shader1"))sb.AppendLine("UNASSIGNED "+r.name+" "+r.bounds);
foreach(var name in new[]{"Phone","Pencil","Paper"})foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name==name&&t.GetComponent<Collider>()))sb.AppendLine("INTERACT "+name+" "+t.position+" "+t.GetComponent<Collider>().bounds);
return sb.ToString();
