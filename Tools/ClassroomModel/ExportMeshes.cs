using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class ExportClassroomMeshes{
public static string Run(){
string dir="Tools/ClassroomModel/MeshTools/data";Directory.CreateDirectory(dir);
var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/ClassroomRuntime/ClassroomModel.prefab");
var meshes=model.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).Distinct().Where(m=>m.subMeshCount==1 && m.GetIndexCount(0)>60000).ToArray();
for(int i=0;i<meshes.Length;i++){
var m=meshes[i];var v=m.vertices;var n=m.normals;var uv=m.uv;var ix=m.triangles;
using(var w=new BinaryWriter(File.Create(dir+"/"+i+".bin"))){w.Write(v.Length);w.Write(ix.Length);foreach(var p in v){w.Write(p.x);w.Write(p.y);w.Write(p.z);}for(int j=0;j<v.Length;j++){var norm=n.Length>j?n[j]:Vector3.up;var tex=uv.Length>j?uv[j]:Vector2.zero;w.Write(norm.x);w.Write(norm.y);w.Write(norm.z);w.Write(tex.x);w.Write(tex.y);}foreach(var x in ix)w.Write(x);}
}
File.WriteAllLines(dir+"/names.txt",meshes.Select(m=>m.name));
return "Exported "+meshes.Length+" high-detail meshes.";
}}
