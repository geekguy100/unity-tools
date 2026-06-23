using System;

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Reflection;
#endif

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class ResetOnPlayModeAttribute : Attribute
{
    [Flags] public enum PlayModeState { None = 0, PlayModeEntered = 1, PlayModeExiting = 2 };
    public PlayModeState ResetState { get; private set; }

    public ResetOnPlayModeAttribute(PlayModeState state)
    {
        ResetState = state;
    }

#if UNITY_EDITOR
    private bool IsValid(PlayModeStateChange playModeState)
    {
        if (ResetState == PlayModeState.None) return false;
        if (playModeState == PlayModeStateChange.EnteredPlayMode && (ResetState & PlayModeState.PlayModeEntered) != 0) return true;
        if (playModeState == PlayModeStateChange.ExitingPlayMode && (ResetState & PlayModeState.PlayModeExiting) != 0) return true;
        return false;
    }

    [InitializeOnLoad]
    private static class Resetter
    {
        private const string METHOD_NAME = "PlayModeReset";
        private const string ATTR_NAME = nameof(ResetOnPlayModeAttribute);

        static Resetter()
        {
            EditorApplication.playModeStateChanged += PerformReset;
        }

        private static void PerformReset(PlayModeStateChange state)
        {
            var guids = AssetDatabase.FindAssets("t:ScriptableObject a:assets");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                TryInvokeReset(asset, path, state);
            }
        }

        private static void TryInvokeReset(ScriptableObject target, string path, PlayModeStateChange state)
        {
            var targetType = target.GetType();
            var attribute = targetType.GetCustomAttribute<ResetOnPlayModeAttribute>();
            if (attribute == null || !attribute.IsValid(state)) return;

            var method = targetType.GetMethod(METHOD_NAME, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (method == null)
            {
                Debug.LogError($"Asset at path '{path}' has {ATTR_NAME} but does not implement the {METHOD_NAME} method.", target);
                return;
            }

            method.Invoke(target, Array.Empty<object>());
        }
    }
#endif
}