namespace ClassroomPrototype
{
    internal static class UIInteraction
    {
        public static void ClearSelection()
        {
            var current = UnityEngine.EventSystems.EventSystem.current;
            if (current != null)
                current.SetSelectedGameObject(null);
        }
    }
}
