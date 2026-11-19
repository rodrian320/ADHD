using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStudentAppearance
{
    private const string Folder = "Assets/Art/Prototype/Materials/";

    [MenuItem("Prototype/Style classmates")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var people = GameObject.Find("PlaceholderArt/People").transform;
        var ochre = Cloth("Ochre", new Color(.78f,.54f,.20f));
        var teal = Cloth("Teal", new Color(.20f,.52f,.53f));
        var plum = Cloth("Plum", new Color(.52f,.32f,.52f));
        var coral = Cloth("Coral", new Color(.73f,.38f,.30f));
        var navy = Cloth("Navy", new Color(.24f,.32f,.47f));
        var sage = Cloth("Sage", new Color(.43f,.57f,.40f));
        var cream = Cloth("Cream", new Color(.78f,.72f,.59f));
        var brown = Cloth("HairBrown", new Color(.24f,.14f,.09f));
        var dark = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dark.mat");
        Style(people,"TalkingStudent",ochre,null,null);
        Style(people,"TalkingFriend",teal,"Ponytail",brown);
        Style(people,"FocusedStudent",sage,null,null);
        Style(people,"SneezingStudent",navy,null,null);
        Style(people,"FrontLeftStudent",coral,"Bob",dark);
        Style(people,"FrontCenterStudent",plum,"Ponytail",brown);
        Style(people,"MiddleLeftStudent",cream,null,null);
        Style(people,"MiddleRightStudent",ochre,"Bun",dark);
        Style(people,"BackStudent0",teal,null,null);
        Style(people,"BackStudent1",coral,"Bob",brown);
        Style(people,"BackStudent2",plum,null,null);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=people.gameObject;
    }

    private static Material Cloth(string name,Color color)
    {
        string path=Folder+"Student"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material!=null) return material;
        material=new Material(AssetDatabase.LoadAssetAtPath<Material>(Folder+"Students.mat")) { name="Student"+name, color=color };
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    private static void Style(Transform people,string name,Material clothing,string hairstyle,Material hair)
    {
        var person=people.Find(name);
        if(person==null) throw new InvalidOperationException("Missing classmate: "+name);
        foreach(var renderer in person.GetComponentsInChildren<Renderer>(true))
            if(renderer.name=="Torso" || renderer.name=="Arm")
            { Undo.RecordObject(renderer,"Change classmate clothing"); renderer.sharedMaterial=clothing; }
        if(hairstyle==null) return;
        var head=person.Find("PlaceholderVisual/UpperBodyPivot/HeadPivot");
        var cap=head.Find("Hair").GetComponent<Renderer>();
        Undo.RecordObject(cap,"Change classmate hair"); cap.sharedMaterial=hair;
        var group=head.Find("HairStyle");
        if(group!=null)
        {
            if(hairstyle=="Bob") ConfigureBob(head,group,hair);
            return;
        }
        var obj=new GameObject("HairStyle"); Undo.RegisterCreatedObjectUndo(obj,"Add placeholder hairstyle");
        group=obj.transform; group.SetParent(head,false);
        if(hairstyle=="Bob")
        {
            ConfigureBob(head,group,hair);
        }
        else if(hairstyle=="Ponytail")
        {
            Part(group,"Back",new Vector3(0,.20f,.12f),new Vector3(.32f,.22f,.19f),hair);
            Part(group,"Tail",new Vector3(0,.08f,.24f),new Vector3(.15f,.39f,.17f),hair);
            Part(group,"Tie",new Vector3(0,.23f,.22f),new Vector3(.09f,.07f,.10f),clothing);
        }
        else Part(group,"Bun",new Vector3(0,.35f,.10f),new Vector3(.20f,.19f,.20f),hair);
    }

    [MenuItem("Prototype/Refine bob hairstyles")]
    public static void RefineBobHairstyles()
    {
        if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        foreach(string name in new[]{"FrontLeftStudent","BackStudent1"})
        {
            var head=GameObject.Find("PlaceholderArt/People/"+name).transform.Find("PlaceholderVisual/UpperBodyPivot/HeadPivot");
            ConfigureBob(head,head.Find("HairStyle"),head.Find("Hair").GetComponent<Renderer>().sharedMaterial);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
    }

    private static void ConfigureBob(Transform head,Transform group,Material hair)
    {
        // One continuous shell covers the scalp; the shorter front edge leaves the face open.
        foreach(string name in new[]{"Back","Left","Right"})
        {
            var old=group.Find(name);
            if(old!=null) { Undo.RecordObject(old.gameObject,"Replace separated hair pieces"); old.gameObject.SetActive(false); }
        }
        var cap=head.Find("Hair").gameObject;
        Undo.RecordObject(cap,"Replace hair cap"); cap.SetActive(false);
        var shell=group.Find("BobShell");
        if(shell==null)
        {
            var obj=new GameObject("BobShell",typeof(MeshFilter),typeof(MeshRenderer));
            Undo.RegisterCreatedObjectUndo(obj,"Add continuous bob hairstyle");
            shell=obj.transform; shell.SetParent(group,false);
        }
        shell.GetComponent<MeshFilter>().sharedMesh=BobMesh();
        shell.GetComponent<MeshRenderer>().sharedMaterial=hair;
    }

    private static Mesh BobMesh()
    {
        const string path="Assets/Art/Prototype/BobHair.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing!=null) return existing;
        const int rings=20, sectors=48;
        var vertices=new Vector3[(rings+1)*(sectors+1)];
        var normals=new Vector3[vertices.Length];
        var triangles=new int[rings*sectors*6];
        for(int r=0;r<=rings;r++)
            for(int s=0;s<=sectors;s++)
            {
                float phi=s*2*Mathf.PI/sectors;
                float front=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Cos(phi)+.1f)/.9f));
                float theta=Mathf.Lerp(145,65,front)*Mathf.Deg2Rad*r/rings;
                float radius=theta>Mathf.PI*.5f?Mathf.Max(.90f,Mathf.Sin(theta)):Mathf.Sin(theta);
                int index=r*(sectors+1)+s;
                vertices[index]=new Vector3(.195f*radius*Mathf.Sin(phi),.13f+.235f*Mathf.Cos(theta),.015f-.20f*radius*Mathf.Cos(phi));
                normals[index]=new Vector3(Mathf.Sin(theta)*Mathf.Sin(phi)/.195f,Mathf.Max(0,Mathf.Cos(theta))/.235f,-Mathf.Sin(theta)*Mathf.Cos(phi)/.20f).normalized;
                if(r<rings && s<sectors)
                {
                    int t=(r*sectors+s)*6, next=index+sectors+1;
                    triangles[t]=index; triangles[t+1]=index+1; triangles[t+2]=next;
                    triangles[t+3]=index+1; triangles[t+4]=next+1; triangles[t+5]=next;
                }
            }
        var mesh=new Mesh { name="ContinuousBobHair",vertices=vertices,normals=normals,triangles=triangles };
        mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path); return mesh;
    }

    private static void Part(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var part=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Undo.RegisterCreatedObjectUndo(part,"Add hair shape"); part.name=name;
        part.transform.SetParent(parent,false); part.transform.localPosition=position; part.transform.localScale=scale;
        part.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
