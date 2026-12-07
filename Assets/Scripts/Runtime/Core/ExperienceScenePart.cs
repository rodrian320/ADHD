using UnityEngine;

namespace ClassroomPrototype
{
    // All references in this registry belong to this scene, so Unity can serialize them safely.
    public sealed class ExperienceScenePart : MonoBehaviour
    {
        public int partId;
        public GameObject content;
        public Object[] objects = System.Array.Empty<Object>();
        public Light initialSun;
    }
}
