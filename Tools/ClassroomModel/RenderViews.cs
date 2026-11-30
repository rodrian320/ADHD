using System;
using System.IO;
using UnityEngine;
using UnityEditor;
public static class RenderClassroomViews{
public static string Run(){
var go=new GameObject("TemporaryClassroomReviewCamera",typeof(Camera));go.hideFlags=HideFlags.HideAndDontSave;
var c=go.GetComponent<Camera>();c.enabled=false;c.fieldOfView=75;c.nearClipPlane=.03f;c.farClipPlane=100;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.55f,.7f,.85f);
try{
Shot(c,"student",new Vector3(0,1.22f,-.75f),new Vector3(0,1.22f,5));
Shot(c,"window",new Vector3(0,1.22f,-.75f),new Vector3(8.2f,1,1));
Shot(c,"teacher",new Vector3(0,1.42f,1.4f),new Vector3(0,1,-.75f));
return "Rendered 3 review views.";
}finally{UnityEngine.Object.DestroyImmediate(go);}
}
static void Shot(Camera c,string name,Vector3 position,Vector3 target){
c.transform.position=position;c.transform.LookAt(target);
var rt=new RenderTexture(1200,800,24);var old=RenderTexture.active;
try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(1200,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1200,800),0,0);tex.Apply();File.WriteAllBytes("Tools/ClassroomModel/"+name+".png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);}
finally{RenderTexture.active=old;c.targetTexture=null;UnityEngine.Object.DestroyImmediate(rt);}
}
}
