using UnityEngine;using UnityEngine.Rendering.Universal;
public static class PoseReviewCamera {
 public static object ChatFront(){return Aim(new Vector3(-2,1.3f,-1.15f),new Vector3(-2,.85f,.68f),57);}
 public static object Chat(){return Aim(new Vector3(-4.1f,1.8f,2.9f),new Vector3(-2,.85f,.7f),52);}
 public static object Wide(){return Aim(new Vector3(3.8f,2.5f,4.5f),new Vector3(-.2f,.65f,.1f),65);}
 public static object Hair(){return Aim(new Vector3(-2.3f,1.65f,-.95f),new Vector3(-1.33f,1.05f,-2.15f),42);}
 static object Aim(Vector3 p,Vector3 t,float f){var go=GameObject.Find("SeatingVerificationCamera")??new GameObject("SeatingVerificationCamera");var c=go.GetComponent<Camera>();if(!c)c=go.AddComponent<Camera>();c.enabled=false;c.transform.position=p;c.transform.LookAt(t);c.fieldOfView=f;var d=go.GetComponent<UniversalAdditionalCameraData>();if(!d)d=go.AddComponent<UniversalAdditionalCameraData>();d.renderPostProcessing=true;return true;}
}
