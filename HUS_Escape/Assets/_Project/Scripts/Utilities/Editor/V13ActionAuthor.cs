using System;
using System.IO;
using System.Linq;
using HUSEscape.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Prepares a local action graph without modifying the approved Invector controller.</summary>
public static class V13ActionAuthor
{
    private const string Local = "Assets/LocalLicensedMotions/";
    private const string Actions = Local + "V13Actions/";
    private const string Controllers = Local + "Resources/";

    [MenuItem("HUS Escape/Animation/Prepare V13 actions")]
    public static void Prepare()
    {
        V12InvectorAuthor.Prepare();
        var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(Actions + "CMU134_Skate03.anim");
        if (!source || !source.humanMotion)
            throw new InvalidOperationException("The reviewed CMU 134_03 Humanoid take is missing.");

        var ride = PrepareRide(source);
        const string stateName = "Authored Ride";
        string graphPath = Controllers + InvectorGroundDrive.AuthoredActionResource + ".controller";
        Directory.CreateDirectory(Path.GetDirectoryName(graphPath));
        AssetDatabase.Refresh();
        var graph = AssetDatabase.LoadAssetAtPath<AnimatorController>(graphPath);
        if (!graph)
        {
            if (!AssetDatabase.CopyAsset(Controllers + InvectorGroundDrive.ControllerResource + ".controller", graphPath))
                throw new IOException("Could not copy the local Invector graph.");
            graph = AssetDatabase.LoadAssetAtPath<AnimatorController>(graphPath);
        }
        var root = graph.layers[0].stateMachine;
        var state = root.states.Select(entry => entry.state).SingleOrDefault(entry => entry.name == stateName)
            ?? root.AddState(stateName);
        state.motion = ride;
        state.iKOnFeet = false;
        state.writeDefaultValues = true;
        EditorUtility.SetDirty(state);
        PrepareGadgetActions(graph);
        PrepareQuaterniusActions(graph);
        AssetDatabase.SaveAssets();
        Debug.Log("[V13] Prepared the reviewed CMU riding cycle on a copy of the V12 Invector graph.");
    }

    private static void PrepareQuaterniusActions(AnimatorController graph)
    {
        var root = graph.layers[0].stateMachine;
        AttachQuaternius(root, "Crouch Enter", "Crouch_Enter", 1.75f);
        AttachQuaternius(root, "Crouch Exit", "Crouch_Exit", 1.85f);
        AttachQuaternius(root, "Crawl Enter", "Crawl_Enter", 1.7f,
            new[] { 0f, 0f, 0f, .02f, .065f, .105f, .09f, .09f });
        AttachQuaternius(root, "Crawl Idle", "Crawl_Idle_Loop", 1f, new[] { .095f });
        AttachQuaternius(root, "Crawl Forward", "Crawl_Fwd_Loop", 1.35f,
            new[] { .12f, .12f, .065f, .07f, .11f, .095f, .065f, .12f, .12f });
        AttachQuaternius(root, "Crawl Exit", "Crawl_Exit", 1.8f,
            new[] { .09f, .08f, .09f, .03f, 0f, 0f, 0f });
        AttachQuaternius(root, PlayerMotionPresentation.GroundPickupState, "PickUp_Kneeling", 1.1f,
            new[] { 0f, 0f, .09f, .143f, .145f, .146f, .08f, 0f, 0f });

        var layer = graph.layers.SingleOrDefault(x => x.name == PlayerHeldItem.AuthoredLayer);
        var paper = LoadQuaternius("Idle_Paper");
        if (layer != null && paper)
            AddGesture(layer.stateMachine, PlayerHeldItem.PaperState,
                DeriveClip(paper, "Read document", .23f, .77f, true, null), 1f);
        var battery = LoadQuaternius("Bandage_Loop");
        if (layer != null && IsRuntimeGesture(battery))
            AddGesture(layer.stateMachine, PlayerHeldItem.BatteryState,
                DeriveClip(battery, "Battery hand movement", 0f, 1f, false, null), .7f);
    }

    private static AnimationClip LoadQuaternius(string name) =>
        AssetDatabase.LoadAssetAtPath<AnimationClip>(Actions + "Quaternius/Q13_" + name + ".anim");

    private static void AttachQuaternius(AnimatorStateMachine machine, string state, string take, float speed,
        float[] contactOffsets = null)
    {
        var clip = LoadQuaternius(take);
        if (!IsRuntimeGesture(clip)) return;
        if (contactOffsets != null)
            clip = DeriveClip(clip, take + " HUS contact", 0f, 1f,
                take.EndsWith("_Loop", StringComparison.Ordinal), contactOffsets);
        AddGesture(machine, state, clip, speed);
    }

    private static AnimationClip DeriveClip(AnimationClip source, string name, float start, float end,
        bool loop, float[] contactOffsets)
    {
        var path = Actions + "Quaternius/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool create = !clip;
        if (create) clip = new AnimationClip { name = name, frameRate = 30 };
        float duration = (end - start) * source.length;
        int frames = Mathf.CeilToInt(duration * clip.frameRate);
        foreach (var binding in AnimationUtility.GetCurveBindings(source))
        {
            var original = AnimationUtility.GetEditorCurve(source, binding);
            var curve = new AnimationCurve();
            for (int frame = 0; frame <= frames; frame++)
            {
                float fraction = frame / (float)frames;
                float value = original.Evaluate(Mathf.Lerp(start, end, fraction) * source.length);
                if (binding.propertyName == "RootT.y" && contactOffsets != null)
                {
                    // Compensate measured HUS floor penetration without rotating authored joints.
                    float index = fraction * (contactOffsets.Length - 1);
                    int lower = Mathf.FloorToInt(index);
                    value += Mathf.Lerp(contactOffsets[lower], contactOffsets[Mathf.CeilToInt(index)], index - lower);
                }
                if (binding.propertyName == "RootT.x" || binding.propertyName == "RootT.z") value = 0f;
                curve.AddKey(duration * fraction, value);
            }
            for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.loopBlendPositionY = true;
        settings.keepOriginalPositionY = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (create) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void PrepareGadgetActions(AnimatorController graph)
    {
        var drink = AssetDatabase.LoadAssetAtPath<AnimationClip>(Actions + "Soda 13-09.anim");
        var decoy = AssetDatabase.LoadAssetAtPath<AnimationClip>(Actions + "Throw 113-24.anim");
        if (!IsRuntimeGesture(drink) || !IsRuntimeGesture(decoy))
        {
            Debug.LogWarning("[V13] The local gadget clips are unavailable. Existing gadget poses remain selectable.");
            return;
        }

        string maskPath = Actions + "Gadget Upper Body.mask";
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
        if (!mask)
        {
            mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head,
                AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.RightFingers,
                AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.LeftFingers })
                mask.SetHumanoidBodyPartActive(part, true);
            AssetDatabase.CreateAsset(mask, maskPath);
        }

        int index = Array.FindIndex(graph.layers, layer => layer.name == PlayerHeldItem.AuthoredLayer);
        if (index < 0)
        {
            graph.AddLayer(PlayerHeldItem.AuthoredLayer);
            index = graph.layers.Length - 1;
        }
        var layers = graph.layers;
        var layer = layers[index];
        layer.avatarMask = mask;
        layer.defaultWeight = 0f;
        layer.iKPass = true;
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
        EditorUtility.SetDirty(mask);
        graph.layers = layers;
        layer.stateMachine.defaultState = layer.stateMachine.states.Select(entry => entry.state)
            .SingleOrDefault(entry => entry.name == PlayerHeldItem.AuthoredIdleState)
            ?? layer.stateMachine.AddState(PlayerHeldItem.AuthoredIdleState);
        AddGesture(layer.stateMachine, PlayerHeldItem.DrinkState, drink, 1.55f);
        AddGesture(layer.stateMachine, PlayerHeldItem.ThrowState, decoy, 1.3f);
        var interact = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/QuaterniusUALV6/UAL1_Standard.fbx")
            .OfType<AnimationClip>().SingleOrDefault(clip => clip.name.Split('|').Last() == "Interact" && clip.humanMotion);
        if (interact)
        {
            // The imported take can be a PreviewAnimationClip. Bake its authored curves
            // into a regular AnimationClip so Windows retains the hand motion.
            var control = DeriveClip(interact, "Control hand movement", 0f, 1f, false, null);
            if (!IsRuntimeGesture(control))
                throw new InvalidDataException("The Quaternius control gesture did not bake as a runtime Humanoid clip.");
            AddGesture(layer.stateMachine, PlayerHeldItem.UseControlState, control, 1.6f, true);
        }
        EditorUtility.SetDirty(graph);
        Debug.Log("[V13] Added reviewed drink and grounded decoy gestures without overriding the legs.");
    }

    private static bool IsRuntimeGesture(AnimationClip clip) =>
        clip && clip.humanMotion && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out string _, out long id) &&
        id == 7400000;

    private static void AddGesture(AnimatorStateMachine machine, string name, AnimationClip clip, float speed,
        bool mirror = false)
    {
        var state = machine.states.Select(entry => entry.state).SingleOrDefault(entry => entry.name == name)
            ?? machine.AddState(name);
        state.motion = clip;
        state.speed = speed;
        state.mirror = mirror;
        state.iKOnFeet = false;
        state.writeDefaultValues = false;
        EditorUtility.SetDirty(state);
    }

    private static AnimationClip PrepareRide(AnimationClip source)
    {
        string destination = Actions + "Carpet ride.anim";
        var ride = AssetDatabase.LoadAssetAtPath<AnimationClip>(destination);
        bool create = !ride;
        if (create) ride = new AnimationClip { name = "Carpet ride" };

        // Use only the middle of the turn, where both feet remain on the skateboard.
        // Reflect the short portion to make a continuous weight shift without posing bones.
        const int rate = 30;
        float start = source.length * .192f;
        float end = source.length * .672f;
        int frames = Mathf.CeilToInt((end - start) * rate);
        ride.frameRate = rate;
        foreach (var binding in AnimationUtility.GetCurveBindings(source))
        {
            var curve = AnimationUtility.GetEditorCurve(source, binding);
            var keys = new Keyframe[2 * frames + 1];
            for (int i = 0; i < keys.Length; i++)
            {
                float portion = Mathf.Min(i, keys.Length - 1 - i) / (float)frames;
                keys[i] = new Keyframe(i / (float)rate, curve.Evaluate(Mathf.Lerp(start, end, portion)));
            }
            var loop = new AnimationCurve(keys);
            for (int i = 1; i < keys.Length - 1; i++) loop.SmoothTangents(i, 0f);
            AnimationUtility.SetEditorCurve(ride, binding, loop);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(ride);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(ride, settings);
        if (create) AssetDatabase.CreateAsset(ride, destination);
        else EditorUtility.SetDirty(ride);
        return ride;
    }

    public static void BuildWindowsPlaytest()
    {
        Prepare();
        V12InvectorAuthor.BuildWindowsPlaytest();
    }
}
