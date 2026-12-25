using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HUSEscape.World
{
    // Authored on a real set piece by the scene installer. The set piece owns no quest state.
    public sealed class AfterHoursStaging : MonoBehaviour
    {
        public enum Performance { Watch, Limp, Crawl, Rush, Desk, Hover }
        public Performance performanceStyle;
        public Transform actor;
        public AnimationClip pose;
        public Renderer glass;
        public Camera roomCamera;
        public Light portraitLight;
        public bool seated, walking, withdrawBehindOccluder;
        public float entrance = .28f;
        public float departure = .86f;
        public Vector3 path;
        private Vector3 origin;
        private Quaternion facing;
        private Quaternion[] rest;
        private Transform[] joints;
        private RenderTexture picture;
        private MaterialPropertyBlock properties;
        private float nextRender;
        private bool framed, running;
        private int rendered;
        private Transform leftFoot, rightFoot;
        private float lastFloorCorrection;
        private Light environmentalFill;
        private PlayableGraph motion;
        private AnimationClipPlayable performance;
        internal bool PicturePresented => rendered > 0;
        internal bool ActorIsShowing => actor && actor.gameObject.activeSelf;

        private Animator ActorRig()
        {
            var replacement = actor.Find("Uniform student rig");
            return replacement ? replacement.GetComponentInChildren<Animator>(true) :
                actor.GetComponentInChildren<Animator>(true);
        }

        internal void Begin()
        {
            rendered = 0;
            lastFloorCorrection = 0f;
            running = true;
            if (actor)
            {
                origin = actor.localPosition;
                facing = actor.localRotation;
                actor.gameObject.SetActive(false);
                var rig = ActorRig();
                if (rig && pose)
                {
                    rig.enabled = true;
                    rig.applyRootMotion = false;
                    motion = PlayableGraph.Create("After-hours acting");
                    motion.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    performance = AnimationClipPlayable.Create(motion,pose);
                    var channel = AnimationPlayableOutput.Create(motion,"Student",rig);
                    channel.SetSourcePlayable(performance);
                    motion.Play();
                }
            }
            if (roomCamera && glass)
            {
                nextRender = -1f;
                picture = new RenderTexture(384, 224, 16, RenderTextureFormat.ARGB32) {name = "After-hours surface"};
                picture.Create();
                roomCamera.targetTexture = picture;
            }
        }

        internal void Advance(float age, float progress, Camera viewer)
        {
            if (!running || !actor) return;
            bool inFrame = progress >= entrance && progress < departure;
            if (inFrame && withdrawBehindOccluder && viewer && !glass)
            {
                Vector3 aim = actor.position + Vector3.up * 1.26f;
                if (framed && (viewer.transform.position - aim).sqrMagnitude < (performanceStyle == Performance.Rush ? .8f : 3.2f)) inFrame = false;
                if (!framed && inFrame) framed = true;
            }
            actor.gameObject.SetActive(inFrame);
            if (!glass && inFrame && !environmentalFill)
            {
                var fixture = new GameObject("Brief set bounce");
                fixture.transform.SetParent(transform,false);
                environmentalFill = fixture.AddComponent<Light>();
                environmentalFill.type = LightType.Point;
                environmentalFill.range = 2.15f;
                environmentalFill.color = new Color(.65f,.74f,.85f);
                environmentalFill.shadows = LightShadows.None;
            }
            if (environmentalFill)
            {
                environmentalFill.enabled = inFrame;
                float reveal = Mathf.SmoothStep(0,1,Mathf.InverseLerp(entrance,entrance+.17f,progress));
                float hide = Mathf.SmoothStep(0,1,Mathf.InverseLerp(departure,departure-.07f,progress));
                environmentalFill.intensity = .74f * reveal * hide;
                environmentalFill.transform.position = actor.position + Vector3.up * 1.30f -
                    (viewer ? viewer.transform.forward : actor.forward) * .48f;
            }
            if (!inFrame)
            {
                if (glass) glass.enabled = false;
                return;
            }
            float move = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(entrance, departure, progress));
            actor.localPosition = origin + path * move;
            actor.localRotation = facing * Quaternion.Euler(0, Mathf.SmoothStep(0, walking ? 17 : 28, move), 0);
            if (pose)
            {
                float time = performanceStyle switch
                {
                    Performance.Limp => Mathf.Repeat(age * .72f + .052f * Mathf.Sin(age * 8f),pose.length),
                    Performance.Crawl => Mathf.Repeat(age * .55f,pose.length),
                    Performance.Rush => Mathf.Repeat(age * 1.13f,pose.length),
                    Performance.Desk => pose.length * Mathf.Lerp(.52f,.78f,Mathf.SmoothStep(0,1,move)),
                    _ => walking ? Mathf.Repeat(age * .66f,pose.length) :
                        seated ? pose.length * Mathf.Lerp(.46f,.56f,move) : Mathf.Repeat(age * .37f,pose.length)
                };
                if (motion.IsValid())
                {
                    performance.SetTime(time);
                    motion.Evaluate(0);
                }
                actor.localPosition = origin + path * move;
                actor.localRotation = facing * Quaternion.Euler(0, Mathf.SmoothStep(0,walking ? 17 : 28,move),0);
            }
            if (joints == null)
            {
                var rig = ActorRig();
                if (rig && rig.avatar && rig.avatar.isHuman)
                {
                    leftFoot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                    rightFoot = rig.GetBoneTransform(HumanBodyBones.RightFoot);
                    joints = new[] {rig.GetBoneTransform(HumanBodyBones.Head), rig.GetBoneTransform(HumanBodyBones.Neck),
                        rig.GetBoneTransform(HumanBodyBones.Chest)};
                    rest = new Quaternion[joints.Length];
                    for (int i = 0; i < joints.Length; i++) if (joints[i]) rest[i] = joints[i].localRotation;
                }
            }
            if (joints != null)
            {
                for (int i = 0; i < joints.Length; i++)
                {
                    if (!joints[i]) continue;
                    Quaternion basis = pose ? joints[i].localRotation : rest[i];
                    float breath = Mathf.Sin(age * 2.15f);
                    joints[i].localRotation = basis * (i == 0 ?
                        Quaternion.Euler(Mathf.Lerp(21, -4, move), 10 * Mathf.Sin(move * 2.3f), 8 * move) :
                        Quaternion.Euler(breath * (i == 2 ? 1.4f : .7f), 0, 0));
                }
            }

            if (performanceStyle == Performance.Hover)
                actor.position += Vector3.up * (.19f + .045f * Mathf.Sin(age * 2.4f));
            if (!glass && !seated && performanceStyle != Performance.Hover && leftFoot && rightFoot)
            {
                float level = actor.position.y > 9.8f ? 10.88f : actor.position.y > 4.5f ? 5.48f : .08f;
                float sole = Mathf.Min(leftFoot.position.y,rightFoot.position.y) - .054f;
                float correction = Mathf.Clamp(level - sole,-1.3f,1.3f);
                lastFloorCorrection = Mathf.MoveTowards(lastFloorCorrection,correction,
                    Time.deltaTime * (progress < entrance + .13f ? 8f : 2.6f));
                actor.position += Vector3.up * lastFloorCorrection;
            }

            if (!glass || !picture || !viewer) return;
            Vector3 visible = viewer.WorldToViewportPoint(glass.bounds.center);
            bool inView = visible.z > .13f && visible.x > -.1f && visible.x < 1.1f && visible.y > -.1f && visible.y < 1.1f;
            // Opaque walls and furniture occlude the surface in URP's depth buffer.
            // A collider on the glass itself must not veto its optical surface.
            glass.enabled = inView;
            if (!inView || Time.time < nextRender) return;
            nextRender = Time.time + .12f;
            Vector3 look = actor.position + Vector3.up * 1.30f;
            Vector3 localEye = glass.transform.InverseTransformDirection(viewer.transform.position - glass.bounds.center);
            roomCamera.transform.position = look + new Vector3(Mathf.Clamp(localEye.x * .12f,-.45f,.45f), .06f, -2.32f);
            roomCamera.transform.rotation = Quaternion.LookRotation(look - roomCamera.transform.position);
            roomCamera.Render();
            rendered++;
            properties ??= new MaterialPropertyBlock();
            properties.SetTexture("_BaseMap", picture);
            glass.SetPropertyBlock(properties);
        }

        internal void End()
        {
            running = framed = false;
            if (environmentalFill) environmentalFill.enabled = false;
            if (motion.IsValid()) motion.Destroy();
            if (actor)
            {
                actor.localPosition = origin;
                actor.localRotation = facing;
                actor.gameObject.SetActive(false);
            }
            if (glass)
            {
                glass.enabled = false;
                glass.SetPropertyBlock(null);
            }
            if (roomCamera) roomCamera.targetTexture = null;
            if (picture)
            {
                picture.Release();
                Destroy(picture);
            }
            picture = null;
        }
    }
}
