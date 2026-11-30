return UnityEngine.Physics.RaycastAll(new UnityEngine.Vector3(.66f,.3f,-1.5f),UnityEngine.Vector3.down,1f).Select(h=>new{h.collider.name,point=h.point.ToString()}).ToArray();
