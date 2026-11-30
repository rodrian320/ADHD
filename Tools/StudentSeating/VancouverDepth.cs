var root=UnityEngine.GameObject.Find("VancouverCampusExterior").transform;
var ridge=root.Find("DistantWoodedRidge");ridge.localPosition=new UnityEngine.Vector3(75,0,0);ridge.localScale=new UnityEngine.Vector3(1,.65f,2);
var mat=ridge.GetComponent<UnityEngine.Renderer>().sharedMaterial;mat.shader=UnityEngine.Shader.Find("Universal Render Pipeline/Unlit");mat.SetColor("_BaseColor",new UnityEngine.Color(.49f,.64f,.68f));mat.SetFloat("_Cull",0);UnityEditor.EditorUtility.SetDirty(mat);
var lawn=root.Find("ExtendedCampusLawn");lawn.localPosition=new UnityEngine.Vector3(85,-.15f,0);lawn.localScale=new UnityEngine.Vector3(136,.2f,240);
UnityEngine.GameObject.Find("TreeReviewCamera").GetComponent<UnityEngine.Camera>().farClipPlane=250;
UnityEditor.AssetDatabase.SaveAssets();
