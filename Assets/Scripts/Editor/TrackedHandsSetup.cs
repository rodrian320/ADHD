using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.OpenXR;

public static class TrackedHandsSetup
{
    [MenuItem("Prototype/41 Install tracked hands")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play first.");
        var writing = UnityEngine.Object.FindFirstObjectByType<DeskWritingInteraction>();
        if (writing == null) throw new InvalidOperationException("Install the desk writing activity first.");
        EditorSceneManager.SaveScene(writing.gameObject.scene);
        System.IO.Directory.CreateDirectory("Builds/Verification/TrackedHands");
        const string backup="Builds/Verification/TrackedHands/Before.unity";
        if (!System.IO.File.Exists(backup)) System.IO.File.Copy(writing.gameObject.scene.path,backup);
        UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(BuildTargetGroup.Standalone);
        var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
        var tracking=settings.GetFeature<HandTracking>(); var aim=settings.GetFeature<MetaHandTrackingAim>();
        if(tracking==null || aim==null) throw new InvalidOperationException("XR Hands OpenXR features were not registered.");
        tracking.enabled=true; aim.enabled=true; EditorUtility.SetDirty(tracking); EditorUtility.SetDirty(aim); EditorUtility.SetDirty(settings);
        const string materialPath="Assets/Art/Prototype/Materials/TrackedHands.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetColor("_BaseColor",new Color(.72f,.57f,.44f));material.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(material,materialPath);}
        var manager=UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
        var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var ui=UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        foreach(var pointer in UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            bool left=pointer.name.StartsWith("Left");string side=left?"Left":"Right";
            Transform space=pointer.transform.parent;
            var existing=space.Find(side+" Tracked Hand");
            GameObject root=existing!=null?existing.gameObject:new GameObject(side+" Tracked Hand");
            if(existing==null)Undo.RegisterCreatedObjectUndo(root,"Tracked hand");
            root.SetActive(false);root.transform.SetParent(space,false);
            var visual=root.transform.Find("Hand Visual");
            if(visual==null){
                string path="Assets/Samples/XR Hands/1.10.0/HandVisualizer/Prefabs/"+side+" Hand Tracking.prefab";
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(prefab==null)throw new InvalidOperationException("Import XR Hands HandVisualizer sample first.");
                visual=((GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform)).transform;visual.name="Hand Visual";
                Undo.RegisterCreatedObjectUndo(visual.gameObject,"Hand visual");
            }
            visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;
            foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true)){renderer.sharedMaterial=material;renderer.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);}
            var grabObject=Child(root.transform,"Pinch Grab");
            var sphere=Get<SphereCollider>(grabObject);sphere.isTrigger=true;sphere.radius=.30f;
            var direct=Get<XRDirectInteractor>(grabObject);direct.improveAccuracyWithSphereCollider=true;
            direct.interactionLayers=1<<7;direct.interactionManager=manager;
            direct.selectInput=new XRInputButtonReader("Pinch",inputSourceMode:XRInputButtonReader.InputSourceMode.ManualValue);
            direct.selectActionTrigger=XRBaseInputInteractor.InputTriggerType.State;direct.enabled=false;
            var rayObject=Child(root.transform,"Hand Menu Ray");
            var ray=Get<XRRayInteractor>(rayObject);ray.interactionManager=manager;ray.interactionLayers=0;
            ray.rayOriginTransform=rayObject.transform;ray.maxRaycastDistance=5;ray.raycastMask=1<<5;
            ray.enableUIInteraction=false;ray.blockUIOnInteractableSelection=false;
            ray.uiPressInput=new XRInputButtonReader("Menu pinch",inputSourceMode:XRInputButtonReader.InputSourceMode.ManualValue);
            var lineRenderer=Get<LineRenderer>(rayObject);lineRenderer.sharedMaterial=pointer.GetComponent<LineRenderer>().sharedMaterial;
            lineRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;lineRenderer.receiveShadows=false;
            var line=Get<XRInteractorLineVisual>(rayObject);line.lineWidth=.003f;line.lineLength=5;line.smoothMovement=false;line.stopLineAtFirstRaycastHit=true;
            var source=pointer.GetComponent<XRInteractorLineVisual>();line.validColorGradient=source.validColorGradient;line.invalidColorGradient=source.invalidColorGradient;
            line.enabled=false;lineRenderer.enabled=false;
            var controller=Get<TrackedHandInteraction>(root);
            Set(controller,"trackingSpace",space);Set(controller,"mode",mode);Set(controller,"ui",ui);Set(controller,"writing",writing);
            Set(controller,"grab",direct);Set(controller,"ray",ray);Set(controller,"line",line);
            var data=new SerializedObject(controller);data.FindProperty("leftHand").boolValue=left;
            var renderers=visual.GetComponentsInChildren<Renderer>(true);var array=data.FindProperty("handRenderers");array.arraySize=renderers.Length;
            for(int i=0;i<renderers.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];data.ApplyModifiedPropertiesWithoutUndo();
            Set(pointer,"trackedHand",controller);
            var grip=space.Find((left?"LeftHand":"RightHand")+" Desk Grab").GetComponent<DeskWritingHand>();Set(grip,"trackedHand",controller);
            root.SetActive(true);
        }
        var content=AssetDatabase.LoadAssetAtPath<ExperienceUIContent>("Assets/Resources/ExperienceUI.asset");
        content.vrHint="Point and pinch to select. Pinch near the pen to pick it up. Controllers: trigger to select.";
        content.vrIntroduction="Look around naturally. Point your hand and pinch thumb and index finger to select. Pinch near the pen to pick it up, then open your fingers to release. Controllers remain available.";
        EditorUtility.SetDirty(content);
        EditorSceneManager.MarkSceneDirty(writing.gameObject.scene);EditorSceneManager.SaveScene(writing.gameObject.scene);AssetDatabase.SaveAssets();
    }
    private static GameObject Child(Transform parent,string name){var child=parent.Find(name);if(child!=null)return child.gameObject;var go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,name);go.transform.SetParent(parent,false);return go;}
    private static T Get<T>(GameObject go)where T:Component{var found=go.GetComponent<T>();return found!=null?found:Undo.AddComponent<T>(go);}
    private static void Set(UnityEngine.Object target,string field,UnityEngine.Object value){var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
}
