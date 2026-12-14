using HUSEscape.AI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Animations;

namespace HUSEscape.World
{
    /// <summary>Local, unscaled cutscene. The existing journey only records its terminal checkpoint.</summary>
    public sealed class MidnightCinematic : MonoBehaviour
    {
        public MidnightPrologue story;
        public Animator studentModel, secondStudentModel, femaleModel;
        public AnimationClip walk, idle;
        public Material studentSurface, secondStudentSurface, femaleSurface, shadowSurface;
        public Mesh backpackMesh;
        public Material[] backpackSurfaces;
        public Material hiddenCostume, femaleHairSurface;
        public Transform keyboard, handset;
        public Renderer[] cleanedWalls;
        public Material daytimeWall;
        public Font font;
        public Transform campusSet, campusCamera, campusLook, campusWalker, chair;
        public Transform work, exitPath, shadowStart, shadowEnd;
        public TextMesh clock, phone;
        public Light sun, labKey, labFill;
        public Light[] windowLight;
        public AudioClip[] dialogue;
        public AudioClip keys, roomTone, courtyardTone, stepSound;
        public float Duration => 109f;
        public bool Playing { get; private set; }

        private struct Shot
        {
            public readonly float time, fov;
            public readonly Vector3 from, to, aim;
            public Shot(float time, float fov, Vector3 from, Vector3 to, Vector3 aim)
            { this.time = time; this.fov = fov; this.from = from; this.to = to; this.aim = aim; }
        }

        // Interior camera coordinates are relative to the workstation, oriented into the LAB.
        private static readonly Shot[] shots =
        {
            new(0, 43, new(-2.8f,0,-.5f), new(1.6f,.6f,2), Vector3.zero),
            new(12, 48, new(-2.6f,1.45f,2.35f), new(-2.15f,1.28f,1.73f), new(-.15f,1.09f,-.22f)),
            new(20, 46, new(-1.61f,1.44f,1.94f), new(-1.48f,1.46f,1.82f), new(.72f,1.35f,.82f)),
            new(29, 46, new(-.53f,1.52f,2.78f), new(-.54f,1.56f,2.52f), new(-1.02f,1.36f,.59f)),
            new(38, 46, new(-2.22f,1.51f,2.02f), new(-2.02f,1.50f,1.85f), new(-.36f,1.27f,.52f)),
            new(45, 50, new(.86f,1.38f,.46f), new(.62f,1.34f,.36f), new(-.03f,1.04f,-.38f)),
            new(50, 42, new(-.78f,1.58f,.38f), new(-.61f,1.62f,.29f), new(.24f,1.01f,-.65f)),
            new(57, 47, new(-1.42f,1.28f,.64f), new(-2.45f,1.51f,1.54f), new(0,1.1f,-.11f)),
            new(70, 41, new(1.22f,1.08f,-.05f), new(1.43f,1.41f,.21f), new(0,1.15f,0)),
            new(76, 46, new(-1.46f,1.32f,-.03f), new(-1.35f,1.33f,.09f), new(.04f,1.13f,.11f)),
            new(86, 44, new(-1.25f,1.42f,-.08f), new(-1.23f,1.45f,.28f), new(.04f,1.14f,.19f)),
            new(98, 49, new(-1.7f,1.52f,1.42f), new(-.15f,1.88f,3.55f), new(0,1.38f,.25f))
        };
        private static readonly float[] lineTimes = { 20.2f, 23.9f, 33.6f, 39.1f, 58.1f, 76.0f };
        private static readonly string[] captions =
        {
            "Linh: An, về chưa? Muộn rồi đấy.",
            "Minh An: Tí nữa, tao sửa nốt cái lỗi này.",
            "Bảo vệ: Làm xong thì về sớm nhé cháu. Đừng ở đây qua đêm, ban đêm ở đây đáng sợ lắm.",
            "Minh An: Chú cứ đùa. Tí nữa cháu làm xong rồi về ạ.",
            "Minh An: Mệt quá... nghỉ một tí chắc không sao.",
            "Minh An: Trời ơi, 12 giờ đêm rồi á? Mệt quá, ngủ quên mất tiêu... Mình cũng phải về thôi."
        };
        private JourneySceneEntry entry;
        private Camera view;
        private Renderer[] originalRenderers;
        private CameraClearFlags clearFlags;
        private Color background;
        private bool[] originalEnabled;
        private PatrolGuard guard;
        private bool guardEnabled;
        private CharacterController guardMotor;
        private bool guardMotorEnabled;
        private GameObject cast;
        private Animator an, lin, peer, officer;
        private DeskActing deskActing;
        private CinematicSeatedMocap seatedMocap;
        private bool useSeatedMocap;
        private CinematicBackpack backpack;
        private Animator[] outdoorCast;
        private Animator[] labCast;
        private DeskActing[] labSeated;
        private Vector3 keyHome, handsetHome;
        private Material[][] wallOriginals;
        private Quaternion handsetRotation;
        private float nextCrowdFrame;
        private readonly float[] voiceSamples=new float[128];
        private readonly System.Collections.Generic.Dictionary<Animator,(Transform bone,Quaternion rest)> jaws=new();
        private AudioSource voice, ambience, details, typing;
        private float age, fov;
        private int previouslyShot = -1, currentLine = -1;
        private float captionUntil;
        private bool dawnEnded, chairHeard, showed1830, showedMidnight;
        private GUIStyle title, sub, note;

        public static bool IsBackpackMaterial(Material material) => material &&
            (material.name.Contains("Backpack",System.StringComparison.OrdinalIgnoreCase) ||
             material.name.Contains("CanvasPack",System.StringComparison.OrdinalIgnoreCase));

        public bool Play()
        {
            if (Playing) return true;
            entry = story.expansion.entry;
            view = entry.viewCamera;
            var model = entry.player.GetComponentInChildren<Animator>();
            if (!view || !model || !model.isHuman || !studentModel || !studentModel.isHuman || !entry.Gate.Acquire(this, false))
                return false;
            var sourceGuard = story.dayGuard.GetComponentInChildren<Animator>();
            if (!sourceGuard || !sourceGuard.isHuman)
            {
                entry.Gate.Release(this);
                return false;
            }
            cast = new GameObject("V32 • Diễn viên");
            cast.transform.SetParent(transform, false);
            cast.SetActive(false);
            an = MakeActor(model, "Minh An");
            lin = MakeActor(femaleModel && femaleModel.isHuman ? femaleModel : studentModel, "Linh");
            peer = MakeActor(secondStudentModel && secondStudentModel.isHuman ? secondStudentModel : studentModel, "Sinh viên ca chiều");
            officer = MakeActor(sourceGuard, "Bảo vệ ca chiều");
            outdoorCast = new Animator[22];
            labCast = new Animator[4];
            labSeated = new DeskActing[2];
            for (int i=0;i<outdoorCast.Length;i++)
                outdoorCast[i]=MakeActor(CastTemplate(i),"Sinh viên sân trường "+(i+1));
            for (int i=0;i<labCast.Length;i++)
                labCast[i]=MakeActor(CastTemplate(i+1),"Sinh viên LAB "+(i+1));
            // Actor transforms move on their own marks. No clone keeps a gameplay motor, script or collider.
            cast.SetActive(true);
            var playerMeshes = model.GetComponentsInChildren<Renderer>(true);
            var guardMeshes = sourceGuard.GetComponentsInChildren<Renderer>(true);
            originalRenderers = new Renderer[playerMeshes.Length + guardMeshes.Length];
            System.Array.Copy(playerMeshes, originalRenderers, playerMeshes.Length);
            System.Array.Copy(guardMeshes, 0, originalRenderers, playerMeshes.Length, guardMeshes.Length);
            clearFlags = view.clearFlags;
            background = view.backgroundColor;
            originalEnabled = new bool[originalRenderers.Length];
            for (int i=0; i<originalRenderers.Length; i++)
            {
                originalEnabled[i] = originalRenderers[i].enabled;
                originalRenderers[i].enabled = false;
            }
            fov = view.fieldOfView;
            guard = story.dayGuard;
            guardMotor = guard.GetComponent<CharacterController>();
            guardEnabled = guard.enabled;
            guardMotorEnabled = guardMotor.enabled;
            guard.enabled = guardMotor.enabled = false;
            an.transform.SetPositionAndRotation(work.position, Quaternion.Euler(0,180,0));
            deskActing = new DeskActing(an);
            seatedMocap = GetComponent<CinematicSeatedMocap>();
            useSeatedMocap = seatedMocap && seatedMocap.Begin(an);
            for (int i=0;i<labSeated.Length;i++) labSeated[i]=new DeskActing(labCast[i]);
            backpack=new CinematicBackpack(an,cast.transform,work.position+new Vector3(-.42f,0,.49f),backpackMesh,backpackSurfaces,hiddenCostume);
            if (keyboard) keyHome=keyboard.position;
            if (handset) { handsetHome=handset.position; handsetRotation=handset.rotation; }
            nextCrowdFrame=0;
            if (daytimeWall && cleanedWalls!=null)
            {
                wallOriginals=new Material[cleanedWalls.Length][];
                for (int i=0;i<cleanedWalls.Length;i++)
                {
                    var wall=cleanedWalls[i];
                    if (!wall) continue;
                    wallOriginals[i]=wall.sharedMaterials;
                    wall.sharedMaterials=System.Array.ConvertAll(wallOriginals[i],_=>daytimeWall);
                }
            }
            Debug.Log($"[V33 cinematic] Extras={outdoorCast.Length}; desk cast={labCast.Length}; backpack={backpack.Available}.");
            voice = Channel(); details = Channel(); typing = Channel(); ambience = Channel();
            ambience.loop = true;
            ambience.clip = courtyardTone ? courtyardTone : roomTone;
            ambience.volume = .39f;
            if (ambience.clip) ambience.Play();
            if (keys)
            {
                typing.clip=keys;
                typing.loop=true;
                typing.volume=.24f;
            }
            age = 0;
            previouslyShot = currentLine = -1;
            captionUntil = 0;
            dawnEnded = chairHeard = showed1830 = showedMidnight = false;
            Playing = true;
            Debug.Log("[V32 cinematic] Opening started.");
            return true;
        }

        private Animator MakeActor(Animator template, string label)
        {
            var visual = Instantiate(template.gameObject, cast.transform);
            visual.name = label;
            foreach (var script in visual.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(script);
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            foreach (var audio in visual.GetComponentsInChildren<AudioSource>(true)) Destroy(audio);
            var animator = visual.GetComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var appearance = template == studentModel ? studentSurface :
                template == secondStudentModel ? secondStudentSurface : template == femaleModel ? femaleSurface : null;
            if (appearance)
                foreach (var mesh in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var materials=mesh.sharedMaterials;
                    for (int i=0;i<materials.Length;i++)
                        materials[i]=template==femaleModel && femaleHairSurface && materials[i] &&
                            materials[i].name.Contains("hair",System.StringComparison.OrdinalIgnoreCase)
                                ?femaleHairSurface:appearance;
                    mesh.sharedMaterials=materials;
                }
            if (animator.isHuman && animator.GetBoneTransform(HumanBodyBones.Jaw) is Transform jaw && jaw)
                jaws[animator]=(jaw,jaw.localRotation);
            return animator;
        }

        private AudioSource Channel()
        {
            var source = cast.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        private void Update()
        {
            if (!Playing) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.startButton.wasPressedThisFrame == true)
            {
                Finish(true);
                return;
            }
            age += Time.unscaledDeltaTime;
            if (age >= Duration)
            {
                Finish(false);
                return;
            }
            for (int i=0; i<lineTimes.Length; i++)
            {
                if (age < lineTimes[i] || currentLine >= i) continue;
                currentLine = i;
                var clip = i < dialogue.Length ? dialogue[i] : null;
                if (clip)
                {
                    voice.Stop();
                    voice.clip = clip;
                    voice.pitch = i switch { 0 => 1.035f, 2 => .965f, 4 => .955f, 5 => 1.035f, _ => 1f };
                    voice.volume = i switch { 2 => .87f, 4 => .74f, _ => .95f };
                    voice.Play();
                }
                captionUntil = lineTimes[i] + (clip ? Mathf.Max(clip.length / voice.pitch + .35f,3.1f) : 3.6f);
                Debug.Log($"[V32 cinematic] Dialogue {i+1}, audio={clip != null}");
            }
            if (!chairHeard && age >= 69.8f)
            {
                chairHeard = true;
                if (story.chair) details.PlayOneShot(story.chair,.22f);
            }
            if (age >= 69.8f && !dawnEnded)
            {
                dawnEnded = true;
                RestoreWalls();
                // The authored night lighting/guard placement is shared with V31.
                story.expansion.SetIntro(4);
                story.Restore();
                guard.enabled = guardMotor.enabled = false;
            }
            if (age>=12 && roomTone && ambience.clip!=roomTone)
            { ambience.clip=roomTone; ambience.Play(); }
            float sunset = Window(43,57);
            if (labKey) labKey.intensity = dawnEnded ? 0 : Mathf.Lerp(10, 1, sunset);
            if (labFill) labFill.intensity = dawnEnded ? 0 : Mathf.Lerp(11, 2, sunset);
            if (windowLight != null)
                foreach (var light in windowLight)
                    if (light)
                    {
                        light.enabled = age >= 12 && !dawnEnded;
                        light.intensity = Mathf.Lerp(14f, .6f, sunset);
                    }
            ambience.volume = .39f * (1 - Window(48,65));
            if (typing.clip)
            {
                bool usesKeys = age >= 12 && age < 62 && (age < 20 || age >= 43);
                if (usesKeys && age<57.4f && !typing.isPlaying) typing.Play();
                else if ((!usesKeys || age>=57.4f) && typing.isPlaying) typing.Stop();
            }
            if (clock) clock.text = ClockAt(age);
            if (phone) phone.text = age < 69.8f ? "Linh • Hạn nộp 08:00" : "00:00";
            if (story.screen)
            {
                bool deskActive = age >= 12;
                story.screen.gameObject.SetActive(deskActive);
                if (deskActive)
                    story.screen.text = age < 67.8f ? "/* HẠN NỘP 08:00 */\nawait BuildAsync();\nif (!tests.Passed) return;\nSubmit(project);" :
                        "LAB • PHIÊN LÀM VIỆC ĐÃ KHÓA";
            }
            if (!showed1830 && age >= 56f)
            {
                showed1830 = true;
                Debug.Log("[V36 cinematic] 18:30");
            }
            if (!showedMidnight && age >= 69.8f)
            {
                showedMidnight = true;
                Debug.Log("[V36 cinematic] 00:00");
            }
        }

        internal static string ClockAt(float time) => time < 56f ? "17:30" : time < 69.8f ? "18:30" : "00:00";

        private void LateUpdate()
        {
            if (!Playing || !cast) return;
            int shot = 0;
            for (int i=1; i<shots.Length && age >= shots[i].time; i++) shot=i;
            if (previouslyShot != shot)
            {
                previouslyShot=shot;
                Debug.Log($"[V32 cinematic] Shot {shot+1} at {age:F1}s.");
            }
            bool outside = shot==0 && campusSet;
            if (campusSet) campusSet.gameObject.SetActive(outside);
            if (sun) sun.enabled=outside;
            view.clearFlags = outside ? CameraClearFlags.SolidColor : clearFlags;
            view.backgroundColor = outside ? new Color(.47f,.61f,.73f) : background;
            an.gameObject.SetActive(shot>0);
            UpdateExtras(outside);
            if (outside)
            {
                lin.gameObject.SetActive(false);
                peer.gameObject.SetActive(false);
                officer.gameObject.SetActive(false);
            }
            else
            {
                float lifting = Window(100.4f,104.5f);
                var seated = work.position + new Vector3(0,0,.15f);
                an.transform.SetPositionAndRotation(seated + new Vector3(0,0,.36f * lifting),
                    Quaternion.Euler(0,180 + 180 * Window(103.0f,107.8f),0));
                float asleep=Window(62.1f,66.7f)*(1-Window(70.1f,73.7f));
                var bag=backpack.Available?backpack.Pickup:work.position+new Vector3(-.39f,.31f,.50f);
                bool mocapPose = useSeatedMocap && seatedMocap.Pose(age, work.position);
                if (!mocapPose) deskActing.Pose(age,lifting,work.position,asleep,handsetHome,bag);
                backpack.Place(deskActing.RightHand,Window(100.0f,101.9f),age>=105.8f);
                if (!useSeatedMocap && keyboard) keyboard.position=keyHome+
                    (Vector3.left*.43f+Vector3.back*.12f)*Window(60.8f,62.5f);
                if (!useSeatedMocap && handset)
                {
                    float grip=Window(74.75f,76.25f)*(1-Window(84.0f,85.2f));
                    var wrist=deskActing.RightHand;
                    handset.SetPositionAndRotation(Vector3.Lerp(handsetHome,wrist.position+an.transform.forward*.045f,grip),
                        Quaternion.Slerp(handsetRotation,Quaternion.LookRotation(-an.transform.forward,Vector3.up)*Quaternion.Euler(-18,0,0),grip));
                }
                if (chair) chair.localPosition=new Vector3(0,0,.27f * lifting - (useSeatedMocap ? .105f : 0));
                TravelActor(lin, work.position+new Vector3(1.36f,0,1.46f), work.position+new Vector3(1.25f,0,4.0f), Window(27,31), age<31, true);
                peer.gameObject.SetActive(false);
                TravelActor(officer, work.position+new Vector3(-4.35f,0,4.7f), work.position+new Vector3(-2.2f,0,.72f), Window(28,33), age>=28 && age<49, true);
                if (age>=41 && age<49)
                    TravelActor(officer, work.position+new Vector3(-2.2f,0,.72f), work.position+new Vector3(-4.35f,0,4.7f), Window(41,49), true);
                if (age is >= 19.8f and < 26.1f) EchoGesture(lin, 20.15f, 21.2f, 23.6f, 17f);
                if (age is >= 33f and < 38.8f) EchoGesture(officer, 33.4f, 34.8f, 37.8f, 12f);
            }
            UpdateSpeaking();
            var authored = shots[shot];
            float duration=(shot+1<shots.Length ? shots[shot+1].time : Duration)-authored.time;
            float elapsed=(age-authored.time)/duration;
            Vector3 position = (outside ? campusCamera.position : work.position) + Vector3.Lerp(authored.from,authored.to,Smooth(elapsed));
            Vector3 target = outside ? campusLook.position : work.position+authored.aim;
            if (useSeatedMocap && authored.time == 50f)
                target = Vector3.Lerp(target, seatedMocap.ClockPosition, Window(54f, 56f));
            if (shot==shots.Length-1)
                target=Vector3.Lerp(target,an.transform.position+Vector3.up*1.46f,Window(104.2f,108.5f));
            Quaternion orientation=Quaternion.LookRotation(target-position,Vector3.up);
            float handoff=Window(104.2f,108.85f);
            if (handoff>0)
            {
                GameplayCameraPose(story.Spawn.position,story.Spawn.rotation,out var livePosition,out var liveRotation);
                position=Vector3.Lerp(position,livePosition,handoff);
                orientation=Quaternion.Slerp(orientation,liveRotation,handoff);
            }
            view.transform.SetPositionAndRotation(position,orientation);
            view.fieldOfView=Mathf.Lerp(authored.fov,fov,handoff);
        }

        private Animator CastTemplate(int index) => (index%4) switch
        {
            0 when femaleModel && femaleModel.isHuman => femaleModel,
            2 when femaleModel && femaleModel.isHuman => femaleModel,
            3 when secondStudentModel && secondStudentModel.isHuman => secondStudentModel,
            _ => studentModel
        };

        private void UpdateSpeaking()
        {
            var speaker=currentLine switch { 0=>lin, 2=>officer, _=>an };
            float amplitude=0;
            if (speaker && voice.isPlaying && age<captionUntil)
            {
                voice.GetOutputData(voiceSamples,0);
                foreach (float sample in voiceSamples) amplitude+=sample*sample;
                amplitude=Mathf.Clamp01(Mathf.Sqrt(amplitude/voiceSamples.Length)*8f);
            }
            foreach (var pair in jaws)
                if (pair.Value.bone)
                    pair.Value.bone.localRotation=pair.Value.rest*Quaternion.Euler(pair.Key==speaker? amplitude*14:0,0,0);
        }

        private void UpdateExtras(bool outside)
        {
            if (age<nextCrowdFrame) return;
            nextCrowdFrame=age+1f/25f;
            for (int i=0; i<outdoorCast.Length; i++)
            {
                var extra=outdoorCast[i];
                if (!outside) { extra.gameObject.SetActive(false); continue; }
                int row=i/6, column=i%6;
                float z=37.9f+row*3.7f+Mathf.Sin(i*2.37f)*.64f;
                float x=-13.8f+column*2.72f+Mathf.Cos(i*1.63f)*.65f;
                var at=new Vector3(x,180.12f,z);
                bool walking=column%3!=0;
                float travel=walking ? Mathf.Clamp01((age+i*.24f)/(13f+i*.42f)) : .997f;
                var exit=walking ? at+new Vector3((row%2==0?1:-1)*(3.8f+column*.30f),0,.28f+(i%3)*.28f) : at+new Vector3(.48f,0,.75f);
                TravelActor(extra,at,exit,travel,true);
                if (walking && i % 5 == 2 && travel < .96f && useSeatedMocap && seatedMocap.Wave)
                    ClipPose.Sample(extra, seatedMocap.Wave, 1.28f + Mathf.PingPong(age + i * .17f, 5.25f));
            }
            for (int i=0;i<labCast.Length;i++)
            {
                var extra=labCast[i];
                float leaving=34.6f+i*4.4f;
                bool visible=!outside && age<leaving+7f;
                if (!visible) { extra.gameObject.SetActive(false); continue; }
                Vector3 at=work.position+new Vector3(-1.58f-i*.97f,0,2.8f+(i%2)*2.77f);
                if (i<labSeated.Length && age<leaving)
                {
                    extra.gameObject.SetActive(true);
                    extra.transform.SetPositionAndRotation(at,Quaternion.Euler(0,180,0));
                    float stand=Window(leaving-2.3f,leaving);
                    if (useSeatedMocap && seatedMocap.Conversation && age < leaving - 2.3f)
                    {
                        ClipPose.Sample(extra, seatedMocap.Conversation, 3.5f + Mathf.PingPong(age + i * 1.7f, 8.6f));
                        var foot = extra.GetBoneTransform(HumanBodyBones.LeftFoot);
                        var other = extra.GetBoneTransform(HumanBodyBones.RightFoot);
                        extra.transform.position += Vector3.up * (at.y + .082f - Mathf.Min(foot.position.y, other.position.y));
                    }
                    else
                    {
                        ClipPose.Release(extra);
                        labSeated[i].Pose(age,stand,at-new Vector3(0,0,.18f),0,at,at);
                    }
                }
                else
                    TravelActor(extra,at,work.position+new Vector3(-7.45f,0,7.33f),
                        Window(leaving,leaving+7f),true);
            }
        }

        private void EchoGesture(Animator speaker, float start, float accent, float end, float size)
        {
            if (!speaker || !speaker.gameObject.activeSelf || !speaker.isHuman) return;
            float weight = Window(start, accent) * (1f - Window(accent, end));
            if (speaker.GetBoneTransform(HumanBodyBones.Head) is Transform head && head)
                head.rotation = Quaternion.AngleAxis(5f * Mathf.Sin((age - start) * 4f) * weight, speaker.transform.right) * head.rotation;
            if (speaker.GetBoneTransform(HumanBodyBones.RightLowerArm) is Transform lower && lower)
                lower.rotation = Quaternion.AngleAxis(-size * weight, speaker.transform.right) * lower.rotation;
        }

        private void TravelActor(Animator actor, Vector3 start, Vector3 end, float along, bool active, bool faceDesk=false)
        {
            actor.gameObject.SetActive(active);
            if (!active) return;
            var direction = faceDesk && (along>=.99f || actor==lin && age<27) ?
                work.position-Vector3.Lerp(start,end,along) : end-start;
            direction.y=0;
            var rotation=Quaternion.LookRotation(direction,Vector3.up);
            actor.transform.SetPositionAndRotation(Vector3.Lerp(start,end,along),rotation);
            if (walk && actor.isHuman)
            {
                bool moving = along > .001f && along < .997f;
                var clip=moving || !idle ? walk : idle;
                float time=Mathf.Repeat(age*(moving ? .90f : .68f),clip.length);
                ClipPose.Sample(actor,clip,time);
                actor.transform.SetPositionAndRotation(Vector3.Lerp(start,end,along),rotation);
                // Add a slight head acknowledgement without changing the walking body motion.
                if (!moving && actor.GetBoneTransform(HumanBodyBones.Head) is Transform head)
                    head.rotation = head.rotation * Quaternion.Euler(Mathf.Sin(age*4.1f)*3f,Mathf.Sin(age*2.4f)*3f,0);
            }
        }

        private static float Smooth(float fraction) => Mathf.SmoothStep(0,1,Mathf.Clamp01(fraction));
        private float Window(float from,float to) => Smooth((age-from)/(to-from));

        public void Finish(bool skipped)
        {
            if (!Playing) return;
            Playing=false;
            // Leave the same saved stage regardless of elapsed time or skipping.
            story.expansion.SetIntro(5);
            story.Restore();
            guard.enabled=true;
            guardMotor.enabled=true;
            StopPresentation();
            if (!entry.floorSave.TryPlacePrologueActor(story.Spawn)) Debug.LogWarning("[V32 cinematic] Wake mark blocked; retained existing safe position.");
            GameplayCameraPose(entry.player.transform.position,entry.player.transform.rotation,out var position,out var orientation);
            view.transform.SetPositionAndRotation(position,orientation);
            entry.Gate.Release(this);
            Debug.Log($"[V32 cinematic] {(skipped?"Skipped":"Completed")}; wake checkpoint {story.expansion.Intro}.");
        }

        private void GameplayCameraPose(Vector3 position,Quaternion rotation,out Vector3 cameraPosition,out Quaternion orientation)
        {
            Vector3 point=position+Vector3.up*1.42f;
            cameraPosition=point-rotation*Vector3.forward*2.95f+Vector3.up*.33f;
            if (Physics.Linecast(point,cameraPosition,out var hit,~(1<<2),QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(entry.player.transform))
                cameraPosition=Vector3.Lerp(point,hit.point,.86f);
            orientation=Quaternion.LookRotation(point-cameraPosition,Vector3.up);
        }

        private void RestoreWalls()
        {
            if (wallOriginals==null) return;
            for (int i=0;i<wallOriginals.Length;i++)
                if (cleanedWalls[i] && wallOriginals[i]!=null) cleanedWalls[i].sharedMaterials=wallOriginals[i];
            wallOriginals=null;
        }

        private void StopPresentation()
        {
            RestoreWalls();
            if (originalRenderers != null)
                for (int i=0;i<originalRenderers.Length;i++)
                    if (originalRenderers[i]) originalRenderers[i].enabled=originalEnabled[i];
            if (view) { view.fieldOfView=fov; view.clearFlags=clearFlags; view.backgroundColor=background; }
            if (campusSet) campusSet.gameObject.SetActive(false);
            if (sun) sun.enabled=false;
            if (labKey) labKey.intensity=0;
            if (labFill) labFill.intensity=0;
            if (windowLight != null)
                foreach (var light in windowLight)
                    if (light) light.enabled = false;
            if (clock) clock.gameObject.SetActive(true);
            if (chair) chair.localPosition=Vector3.zero;
            backpack?.Dispose();
            if (seatedMocap) seatedMocap.End();
            useSeatedMocap = false;
            backpack=null;
            if (keyboard) keyboard.position=keyHome;
            if (handset) handset.SetPositionAndRotation(handsetHome,handsetRotation);
            if (cast)
            {
                if (outdoorCast!=null) foreach (var actor in outdoorCast) ClipPose.Release(actor);
                if (labCast!=null) foreach (var actor in labCast) ClipPose.Release(actor);
                jaws.Clear();
                ClipPose.Release(lin); ClipPose.Release(peer); ClipPose.Release(officer);
                cast.SetActive(false);
                Destroy(cast);
                cast=null;
            }
        }

        private void OnDisable()
        {
            if (!Playing) return;
            Playing=false;
            if (guard) guard.enabled=guardEnabled;
            if (guardMotor) guardMotor.enabled=guardMotorEnabled;
            StopPresentation();
            if (entry && entry.Gate) entry.Gate.Release(this);
        }

        private void OnGUI()
        {
            if (!Playing || Event.current.type != EventType.Repaint) return;
            float scale=Screen.height/1080f;
            float width=Screen.width/scale;
            Matrix4x4 saved=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            title ??= new GUIStyle(GUI.skin.label){font=font,fontSize=64,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            sub ??= new GUIStyle(title){fontSize=37,fontStyle=FontStyle.Bold};
            note ??= new GUIStyle(sub){fontSize=19,alignment=TextAnchor.MiddleRight};
            var color=GUI.color;
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,width,73),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,953,width,127),Texture2D.whiteTexture);
            GUI.color=new Color(.96f,.92f,.84f);
            if (age>=3 && age<11.5f)
            {
                GUI.Label(new Rect(0,303,width,90),"HUS ESCAPE",title);
                GUI.Label(new Rect(0,390,width,50),"Đêm Kinh Hoàng Trước Deadline",sub);
            }
            if (currentLine>=0 && age<captionUntil)
                GUI.Label(new Rect(40,972,width-80,55),captions[currentLine],sub);
            GUI.Label(new Rect(32,1021,width-64,41),"Esc / Start  •  Bỏ qua",note);
            GUI.color=color;
            GUI.matrix=saved;
        }

        private static class ClipPose
        {
            private static readonly System.Collections.Generic.Dictionary<Animator, (PlayableGraph graph, AnimationClip clip)> graphs=new();

            public static void Sample(Animator actor,AnimationClip clip,float time)
            {
                if (!graphs.TryGetValue(actor,out var state) || state.clip!=clip || !state.graph.IsValid())
                {
                    if (state.graph.IsValid()) state.graph.Destroy();
                    var graph=PlayableGraph.Create("Cinematic body motion");
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var motion=AnimationClipPlayable.Create(graph,clip);
                    motion.SetApplyFootIK(false);
                    motion.SetSpeed(0);
                    UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Cast",actor).SetSourcePlayable(motion);
                    graph.Play();
                    state=(graph,clip);
                    graphs[actor]=state;
                }
                state.graph.GetRootPlayable(0).SetTime(time);
                state.graph.Evaluate(0);
            }

            public static void Release(Animator actor)
            {
                if (actor && graphs.Remove(actor,out var state) && state.graph.IsValid()) state.graph.Destroy();
            }
        }
    }
}
