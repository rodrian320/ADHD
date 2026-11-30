using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
public static class OptimizeClassroom {
const string Dir="Assets/Art/Models/ClassroomRuntime";
public static string Run(){
if(!AssetDatabase.IsValidFolder(Dir+"/Meshes"))AssetDatabase.CreateFolder(Dir,"Meshes");
if(!AssetDatabase.IsValidFolder(Dir+"/Maps"))AssetDatabase.CreateFolder(Dir,"Maps");
var names=File.ReadAllLines("Tools/ClassroomModel/MeshTools/data/names.txt");
var root=PrefabUtility.LoadPrefabContents(Dir+"/ClassroomModel.prefab");
try{
for(int n=0;n<names.Length;n++){
var filter=root.GetComponentsInChildren<MeshFilter>(true).First(f=>f.sharedMesh.name==names[n]);
var src=filter.sharedMesh;var bytes=File.ReadAllBytes("Tools/ClassroomModel/MeshTools/data/"+n+".indices");
var indices=new int[bytes.Length/4];Buffer.BlockCopy(bytes,0,indices,0,bytes.Length);
var used=indices.Distinct().ToArray();var map=new Dictionary<int,int>();for(int i=0;i<used.Length;i++)map[used[i]]=i;
var mesh=new Mesh();mesh.name=src.name+"_Optimized";mesh.indexFormat=used.Length>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
var v=src.vertices;var normals=src.normals;var uv=src.uv;var tangents=src.tangents;var uv2=src.uv2;var colors=src.colors;
mesh.vertices=used.Select(i=>v[i]).ToArray();
if(normals.Length==v.Length)mesh.normals=used.Select(i=>normals[i]).ToArray();
if(uv.Length==v.Length)mesh.uv=used.Select(i=>uv[i]).ToArray();
if(uv2.Length==v.Length)mesh.uv2=used.Select(i=>uv2[i]).ToArray();
if(tangents.Length==v.Length)mesh.tangents=used.Select(i=>tangents[i]).ToArray();
if(colors.Length==v.Length)mesh.colors=used.Select(i=>colors[i]).ToArray();
mesh.triangles=indices.Select(i=>map[i]).ToArray();mesh.RecalculateBounds();
AssetDatabase.CreateAsset(mesh,Dir+"/Meshes/Mesh_"+n+".asset");
foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh==src)f.sharedMesh=mesh;
}
foreach(var mat in root.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Distinct()){
if(!mat.shader.name.Contains("Arnold"))continue;
var tex=mat.GetTexture("_BASE_COLOR_MAP");var color=mat.GetColor("_BASE_COLOR");
var rough=mat.GetTexture("_SPECULAR_ROUGHNESS_MAP");var metal=mat.GetTexture("_METALNESS_MAP");
string roughPath=rough?AssetDatabase.GetAssetPath(rough):"";
string metalPath=metal?AssetDatabase.GetAssetPath(metal):"";
if(tex && string.IsNullOrEmpty(metalPath))metalPath=AssetDatabase.GetAssetPath(tex).Replace("-Color.png","-Metallic.png");
Texture2D rtex=Read(roughPath),mtex=Read(metalPath);
mat.shader=Shader.Find("Universal Render Pipeline/Lit");mat.shaderKeywords=Array.Empty<string>();
mat.SetTexture("_BaseMap",tex);mat.SetColor("_BaseColor",color);
mat.SetFloat("_Surface",0);mat.SetFloat("_ZWrite",1);mat.SetFloat("_SrcBlend",1);mat.SetFloat("_DstBlend",0);
mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",.25f);
mat.SetOverrideTag("RenderType","Opaque");mat.renderQueue=-1;mat.enableInstancing=true;
if(rtex||mtex){
int size=512;var packed=new Texture2D(size,size,TextureFormat.RGBA32,false,true);var pixels=new Color32[size*size];
for(int y=0;y<size;y++)for(int x=0;x<size;x++){
float u=(x+.5f)/size,v=(y+.5f)/size;
float m=mtex?mtex.GetPixelBilinear(u,v).r:0;
float smooth=rtex?1-rtex.GetPixelBilinear(u,v).r:.25f;
pixels[y*size+x]=new Color(m,0,0,Mathf.Clamp(smooth,0,.6f));
}
packed.SetPixels32(pixels);packed.Apply();string path=Dir+"/Maps/"+mat.name+"_MetalSmooth.png";
File.WriteAllBytes(path,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(path);
var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.maxTextureSize=512;importer.SaveAndReimport();
mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetFloat("_Smoothness",1);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
}
if(rtex)UnityEngine.Object.DestroyImmediate(rtex);if(mtex)UnityEngine.Object.DestroyImmediate(mtex);
EditorUtility.SetDirty(mat);
}
PrefabUtility.SaveAsPrefabAsset(root,Dir+"/ClassroomModel.prefab");AssetDatabase.SaveAssets();
long total=root.GetComponentsInChildren<MeshFilter>(true).Sum(f=>(long)f.sharedMesh.triangles.Length/3);
return "Optimized classroom: "+total+" triangles. Materials converted to opaque URP Lit.";
}finally{PrefabUtility.UnloadPrefabContents(root);}
}
static Texture2D Read(string path){if(string.IsNullOrEmpty(path)||!File.Exists(path))return null;var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);t.LoadImage(File.ReadAllBytes(path));return t;}
}
