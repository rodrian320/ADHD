using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace ClassroomPrototype
{
    public static class ControllerPoseBindings
    {
        // Quest Link may expose nested Pose controls without the legacy flat aliases.
        // Keep both forms so the same rig works with either OpenXR device layout.
        public static void Ensure(TrackedPoseDriver driver)
        {
            if (driver == null || driver.positionInput.action == null)
                return;
            string prefix = null;
            foreach (var binding in driver.positionInput.action.bindings)
            {
                const string suffix = "/pointerPosition";
                if (binding.path != null && binding.path.EndsWith(suffix))
                {
                    prefix = binding.path.Substring(0, binding.path.Length - suffix.Length);
                    break;
                }
            }
            if (prefix == null)
                return;
            Add(driver.positionInput.action, prefix + "/pointer/position");
            Add(driver.rotationInput.action, prefix + "/pointer/rotation");
            Add(driver.trackingStateInput.action, prefix + "/pointer/trackingState");
            Add(driver.positionInput.action, prefix + "/pointerPose/position");
            Add(driver.rotationInput.action, prefix + "/pointerPose/rotation");
            Add(driver.trackingStateInput.action, prefix + "/pointerPose/trackingState");
        }

        private static void Add(InputAction action, string path)
        {
            if (action == null)
                return;
            foreach (var binding in action.bindings)
                if (binding.path == path)
                    return;
            bool enabled = action.enabled;
            if (enabled)
                action.Disable();
            action.AddBinding(path);
            if (enabled)
                action.Enable();
        }
    }
}
