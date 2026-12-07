using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(-32000)]
    public sealed class ExperienceSceneBootstrap : MonoBehaviour
    {
        [Serializable]
        public sealed class Link
        {
            public int ownerPart, ownerIndex, targetPart, targetIndex;
            public string fieldPath;
            public UnityEngine.Object timelineKey;
        }

        public string[] environmentScenes = { "Assets/Scenes/Classroom.unity", "Assets/Scenes/Homework.unity" };
        public ExperienceScenePart shared;
        public Link[] links = Array.Empty<Link>();
        public bool IsReady
        {
            get; private set;
        }
        public string Failure
        {
            get; private set;
        }
        public int BoundReferences
        {
            get; private set;
        }

        private IEnumerator Start()
        {
            // Environment content is saved inactive: no Awake/OnEnable sees unbound references.
            foreach (string path in environmentScenes)
            {
                if (!SceneManager.GetSceneByPath(path).isLoaded)
                {
                    var load = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
                    if (load == null)
                    {
                        Fail("Could not load " + path);
                        yield break;
                    }
                    yield return load;
                }
            }
            try
            {
                var parts = new Dictionary<int, ExperienceScenePart>();
                foreach (var part in FindObjectsByType<ExperienceScenePart>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!parts.TryAdd(part.partId, part))
                        throw new InvalidOperationException("Duplicate scene part " + part.partId);
                foreach (var link in links)
                {
                    var owner = parts[link.ownerPart].objects[link.ownerIndex];
                    var target = parts[link.targetPart].objects[link.targetIndex];
                    if (owner == null || target == null)
                        throw new MissingReferenceException("Missing reference: " + link.fieldPath);
                    if (link.timelineKey != null)
                        ((PlayableDirector)owner).SetGenericBinding(link.timelineKey, target);
                    else
                        Assign(owner, link.fieldPath.Split('.'), 0, target);
                    BoundReferences++;
                }
                if (parts[1].initialSun != null)
                    RenderSettings.sun = parts[1].initialSun;
                // All three parts are bound before any gameplay component is enabled.
                shared.content.SetActive(true);
                parts[1].content.SetActive(true);
                parts[2].content.SetActive(true);
                IsReady = true;
            }
            catch (Exception exception) { Fail(exception.ToString()); }
        }

        private void Fail(string message)
        {
            Failure = message;
            Debug.LogError("Experience scenes could not initialize: " + message, this);
        }

        // Field paths and registry indices are persisted in SharedSystems. Renaming a bound
        // field requires updating these paths too; FormerlySerializedAs cannot resolve them.
        // Reflection is used only during startup; gameplay keeps its normal typed references.
        public static object Assign(object value, string[] path, int at, UnityEngine.Object target)
        {
            if (at == path.Length)
                return target;
            if (value == null)
                throw new MissingReferenceException("Null container at " + string.Join(".", path));
            if (path[at] == "Array")
                return Assign(value, path, at + 1, target);
            if (path[at].StartsWith("data[", StringComparison.Ordinal))
            {
                int index = int.Parse(path[at].Substring(5, path[at].Length - 6));
                var list = (IList)value;
                list[index] = Assign(list[index], path, at + 1, target);
                return value;
            }
            FieldInfo field = null;
            for (Type type = value.GetType(); type != null && field == null; type = type.BaseType)
                field = type.GetField(path[at], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field == null)
                throw new MissingFieldException(value.GetType().FullName, path[at]);
            field.SetValue(value, Assign(field.GetValue(value), path, at + 1, target));
            return value;
        }
    }
}
