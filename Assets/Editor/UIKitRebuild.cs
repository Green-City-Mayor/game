using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Re-authors the keyframes of the UI animation clips in Assets/_/UI/Animations in place (GUIDs
/// unchanged). Each curve keeps its start and end value (e.g. "scale 1 -> 1.05") so behaviour
/// matches, but timing and easing are ours. Run: Tools > UI Kit > Re-author Animation Clips
/// </summary>
public static class UIKitRebuild
{
    private const string Root = "Assets/_/UI/Animations";

    public static void RebuildClipsBatch()
    {
        int code = 1;
        try { RebuildClips(); code = 0; }
        catch (System.Exception ex) { Debug.LogError($"[UIKitRebuild] failed: {ex}"); }
        finally { if (Application.isBatchMode) EditorApplication.Exit(code); }
    }

    [MenuItem("Tools/UI Kit/Re-author Animation Clips")]
    public static void RebuildClips()
    {
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { Root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) continue;
            string role = Path.GetFileNameWithoutExtension(path);
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var old = AnimationUtility.GetEditorCurve(clip, binding);
                if (old == null || old.length == 0) continue;
                float from = old.keys[0].value;
                float to = old.keys[old.length - 1].value;
                AnimationUtility.SetEditorCurve(clip, binding, Author(role, binding.propertyName, from, to));
            }
            EditorUtility.SetDirty(clip);
            count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[UIKitRebuild] re-authored {count} clips");
    }

    private static AnimationCurve Author(string role, string property, float from, float to)
    {
        bool scale = property.StartsWith("m_LocalScale");
        switch (role)
        {
            case "Highlighted": return Ease(from, to, 0.12f);
            case "Pressed": return Ease(from, to, 0.06f);
            case "Open":
                if (scale && !Mathf.Approximately(from, to))
                    return Keys((0f, from), (0.2f, to + (to - from) * 0.04f), (0.3f, to));
                return Ease(from, to, 0.2f);
            case "Close": return Ease(from, to, 0.18f);
            default: return AnimationCurve.Constant(0f, 0f, to);
        }
    }

    private static AnimationCurve Ease(float from, float to, float duration)
    {
        if (Mathf.Approximately(from, to)) return AnimationCurve.Constant(0f, duration, to);
        // Ease-out: fast start (tangent 2x the average slope), flat landing.
        float slope = (to - from) / duration * 2f;
        return new AnimationCurve(new Keyframe(0f, from, slope, slope), new Keyframe(duration, to, 0f, 0f));
    }

    private static AnimationCurve Keys(params (float t, float v)[] keys)
    {
        var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
        for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyBroken(curve, i, false);
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
        return curve;
    }
}
