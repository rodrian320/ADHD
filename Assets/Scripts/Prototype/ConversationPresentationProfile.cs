using UnityEngine;

namespace ClassroomPrototype
{
    [CreateAssetMenu(menuName = "Open Tabs/Conversation panel layout")]
    public sealed class ConversationPresentationProfile : ScriptableObject
    {
        [HideInInspector] public int readableRevision;
        public Vector2 dialogueMin, dialogueMax;
        public Vector2 informationMin, informationMax;
        public Vector2 choiceMin = new Vector2(.05f, .02f);
        public Vector2 choiceMax = new Vector2(.95f, .29f);
    }
}
