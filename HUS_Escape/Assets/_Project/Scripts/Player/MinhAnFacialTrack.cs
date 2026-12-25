using System;
using UnityEngine;

namespace HUSEscape.Player
{
    public sealed class MinhAnFacialTrack
    {
        [Serializable] private sealed class Cue
        {
            public float start, end;
            public string value;
        }

        [Serializable] private sealed class Cues { public Cue[] mouthCues; }

        private static readonly Cue[][] Dialogue = LoadDialogue();
        private static readonly string[] Channels =
        {
            "An_Round", "An_Wide", "AnJaw", "AnClosed", "AnBlinkL", "AnBlinkR",
            "AnWideL", "AnWideR", "AnBrowDownL", "AnBrowDownR", "AnBrowLift", "An_SmallSmile", "AnFrown",
            "AnPackLift", "AnPackYawL", "AnPackYawR"
        };

        private readonly SkinnedMeshRenderer skin;
        private readonly int[] shape = new int[Channels.Length];
        private readonly Transform leftEye, rightEye;
        private readonly Quaternion leftRest, rightRest;
        private readonly float offset, relaxedLids;
        private Vector2 gaze;
        private Vector4 speech;
        private float blinkAt, previousClock;

        public MinhAnFacialTrack(Animator actor)
        {
            foreach (var candidate in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!candidate.sharedMesh || candidate.sharedMesh.GetBlendShapeIndex("AnBlinkL") < 0)
                    continue;
                skin = candidate;
                break;
            }
            if (!skin) return;
            relaxedLids = skin.sharedMesh.GetBlendShapeIndex("h_expressions.LeyeClose_h") >= 0 ? .23f : 0f;
            for (int i = 0; i < shape.Length; i++)
                shape[i] = skin.sharedMesh.GetBlendShapeIndex(Channels[i]);
            if (actor.isHuman)
            {
                leftEye = actor.GetBoneTransform(HumanBodyBones.LeftEye) ?? Array.Find(skin.bones, bone => bone && bone.name == "LeftEye");
                rightEye = actor.GetBoneTransform(HumanBodyBones.RightEye) ?? Array.Find(skin.bones, bone => bone && bone.name == "RightEye");
                if (leftEye) leftRest = leftEye.localRotation;
                if (rightEye) rightRest = rightEye.localRotation;
            }
            offset = Mathf.Repeat((actor.name.GetHashCode() & 65535) * .173f, 2.1f);
            blinkAt = 2.0f + offset;
        }

        public void Pose(float clock, float delta, int line, float voiceTime, float alert,
            float tired, float pain, float smile, float breathing, Vector2 focus, float sleep = 0)
        {
            if (!skin || !skin.enabled)
                return;

            if (clock < previousClock)
                blinkAt = clock + .7f + offset;
            previousClock = clock;
            if (clock > blinkAt + .23f)
                blinkAt = clock + Mathf.Lerp(2.1f, 5.6f, Mathf.PerlinNoise(clock * .24f, offset));
            float phase = clock - blinkAt;
            float pulse = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.075f, .010f, phase))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.025f, .16f + tired*.11f, phase)));
            float blink = Mathf.Max(sleep, pulse);
            float eyelidRest = relaxedLids * (1 - alert * .57f);
            gaze = Vector2.Lerp(gaze, Vector2.ClampMagnitude(focus, 1), 1 - Mathf.Exp(-delta * 12));
            var look = Quaternion.Euler(-gaze.y * 7.5f,gaze.x * 9.5f,0);
            if (leftEye) leftEye.localRotation = leftRest * look;
            if (rightEye) rightEye.localRotation = rightRest * look;

            speech = Vector4.Lerp(speech, Articulation(line, voiceTime), 1 - Mathf.Exp(-delta * 34f));
            float breath = breathing * (.46f + .35f * Mathf.Sin(clock * Mathf.Lerp(5f, 12f, breathing)));
            Weight(0, speech.x);
            Weight(1, speech.y);
            Weight(2, Mathf.Max(speech.z, 25 * breath + 18 * alert + 18 * pain));
            Weight(3, speech.w);
            Weight(4, 88 * Mathf.Max(eyelidRest, blink));
            Weight(5, 87 * Mathf.Max(eyelidRest, Mathf.Max(sleep, pulse * .96f)));
            Weight(6, alert * 43 * (1 - blink));
            Weight(7, alert * 42 * (1 - blink));
            Weight(8, 55 * Mathf.Max(pain, tired * .65f));
            Weight(9, 52 * Mathf.Max(pain, tired * .60f));
            Weight(10, alert * 60);
            Weight(11, smile * 42);
            Weight(12, pain * 60 + tired * 15);
        }

        public void Carry(float lift,float yaw)
        {
            if (!skin || !skin.enabled) return;
            Weight(13,100*Mathf.Clamp01(lift));
            Weight(14,-yaw*100);
            Weight(15,yaw*100);
        }

        private void Weight(int channel, float value)
        {
            if (shape[channel] >= 0)
                skin.SetBlendShapeWeight(shape[channel], Mathf.Clamp(value, 0, 100));
        }

        private static Vector4 Articulation(int line, float time)
        {
            if (time < 0 || line < 0 || line >= Dialogue.Length || Dialogue[line] == null)
                return default;
            foreach (var cue in Dialogue[line])
            {
                if (time < cue.start || time >= cue.end)
                    continue;
                float edge = Mathf.Clamp01(Mathf.Min(time - cue.start, cue.end - time) / .020f);
                return edge * (cue.value switch
                {
                    "A" => new Vector4(0, 0, 0, 86),
                    "B" => new Vector4(0, 31, 15, 5),
                    "C" => new Vector4(0, 42, 34, 0),
                    "D" => new Vector4(12, 7, 82, 0),
                    "E" => new Vector4(48, 0, 36, 0),
                    "F" => new Vector4(77, 0, 15, 0),
                    "G" => new Vector4(0, 36, 12, 15),
                    "H" => new Vector4(7, 21, 40, 0),
                    _ => Vector4.zero
                });
            }
            return default;
        }

        private static Cue[][] LoadDialogue()
        {
            var tracks = new Cue[6][];
            foreach (int line in new[] {1, 3, 4, 5})
            {
                var data = Resources.Load<TextAsset>(line == 5 ? "MinhAnWakeCues" : "MinhAnDialogue" + line);
                if (data) tracks[line] = JsonUtility.FromJson<Cues>(data.text)?.mouthCues;
            }
            return tracks;
        }
    }
}


