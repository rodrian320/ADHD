var ceiling=GameObject.Find("PlaceholderArt/Room/Ceiling");Undo.RecordObject(ceiling.transform,"Fit ceiling");ceiling.transform.position=new Vector3(.28f,4.42f,.31f);ceiling.transform.localScale=new Vector3(7.9f,.1f,10.1f);Undo.RecordObject(ceiling.GetComponent<Renderer>(),"Restore ceiling");ceiling.GetComponent<Renderer>().enabled=true;
var model=GameObject.Find("ClassroomEnvironment").transform.GetChild(0);
var outsidePlane=model.Find("pPlane1");if(outsidePlane){Undo.RecordObject(outsidePlane.GetComponent<Renderer>(),"Use existing outdoors");outsidePlane.GetComponent<Renderer>().enabled=false;}
var actor=GameObject.Find("PlaceholderArt/People/BackStudent1").transform;Undo.RecordObject(actor,"Clear blackboard sightline");actor.position=new Vector3(2.66284f,-.06f,1.95284f);
PrototypeConfigurationSetup.ValidateSceneReferences();
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Ceiling fitted, duplicate outdoor plane hidden, center sightline cleared, scene references valid.";
