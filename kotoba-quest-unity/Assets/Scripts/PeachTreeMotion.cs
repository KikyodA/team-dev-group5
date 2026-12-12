using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Plays the independent peach-tree animation around its ground pivot.</summary>
[RequireComponent(typeof(Animation))]
public sealed class PeachTreeMotion : MonoBehaviour
{
    private const string ClipName = "PeachTreeSway";
    private AnimationClip runtimeClip;

    private void Start()
    {
        var player = GetComponent<Animation>();
        player.cullingType = AnimationCullingType.AlwaysAnimate;
        var clip = Resources.Load<AnimationClip>("Backgrounds/" + ClipName);
        if (clip == null)
        {
            runtimeClip = CreateClip();
            clip = runtimeClip;
        }
        player.AddClip(clip, ClipName);
        player[ClipName].wrapMode = WrapMode.Loop;
        player.Play(ClipName);
    }

    private void OnDestroy()
    {
        if (runtimeClip != null) Destroy(runtimeClip);
    }

    private static AnimationClip CreateClip()
    {
        // Each key is the tree's angle around its roots, in degrees.
        float[] times = { 0f, 1.05f, 2.25f, 3.6f, 4.55f, 5.9f, 7.1f, 8.45f, 9.6f };
        float[] angles = { -.25f, -1.1f, .7f, 1.85f, .58f, -1.7f, -.8f, .7f, -.25f };
        var rotationZ = new AnimationCurve();
        var rotationW = new AnimationCurve();
        for (int i = 0; i < times.Length; i++)
        {
            float halfAngle = angles[i] * Mathf.Deg2Rad * .5f;
            rotationZ.AddKey(new Keyframe(times[i], Mathf.Sin(halfAngle), 0f, 0f));
            rotationW.AddKey(new Keyframe(times[i], Mathf.Cos(halfAngle), 0f, 0f));
        }

        var clip = new AnimationClip { name = ClipName, legacy = true, wrapMode = WrapMode.Loop, frameRate = 60 };
        clip.SetCurve("", typeof(Transform), "localRotation.x", AnimationCurve.Constant(0, times[^1], 0f));
        clip.SetCurve("", typeof(Transform), "localRotation.y", AnimationCurve.Constant(0, times[^1], 0f));
        clip.SetCurve("", typeof(Transform), "localRotation.z", rotationZ);
        clip.SetCurve("", typeof(Transform), "localRotation.w", rotationW);
        clip.EnsureQuaternionContinuity();
        return clip;
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void RegisterClipImport()
    {
        EditorApplication.delayCall += SaveEditableClip;
        EditorApplication.playModeStateChanged += SaveClipOnReturnToEditMode;
    }

    private static void SaveClipOnReturnToEditMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += SaveEditableClip;
    }

    private static void SaveEditableClip()
    {
        const string path = "Assets/Resources/Backgrounds/PeachTreeSway.anim";
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
            return;
        AssetDatabase.CreateAsset(CreateClip(), path);
        AssetDatabase.SaveAssets();
    }
#endif
}
