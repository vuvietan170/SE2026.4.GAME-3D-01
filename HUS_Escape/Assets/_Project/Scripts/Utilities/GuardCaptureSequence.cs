using System;
using HUSEscape.AI;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HUSEscape.World
{
    /// <summary>A visual hold between a verified guard catch and the existing journey outcome.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class GuardCaptureSequence : MonoBehaviour
    {
        private const string ReducedKey="HUS.V32.ReducedHorrorEffects";
        public static bool ReduceEffects
        {
            get => PlayerPrefs.GetInt(ReducedKey,0)!=0;
            set { PlayerPrefs.SetInt(ReducedKey,value?1:0); PlayerPrefs.Save(); }
        }

        private JourneySceneEntry entry;
        private PatrolGuard attacker;
        private Transform upper, lower, hand;
        private Action resolve;
        private Vector3 cameraStart, cameraEnd;
        private Quaternion cameraRotation;
        private AudioSource audioSource;
        private float start, age;
        private bool impact;
        private const float OriginalImpactTime=.73f, EndTime=2.72f;
        private float ImpactTime => SecurityRoute.CharacterPolish && !dog ? .78f : OriginalImpactTime;
        private static AudioClip impactSound;
        private static Texture2D droplets;
        private static Material batonSurface;
        private Camera cameraView;
        private MinhAnCaptureView captureView;
        private HUSEscape.Player.MinhAnFacialTrack victimFace;
        private bool dog;
        private Animator dogRig;
        private AvatarMask strikeMask;
        private CharacterController dogBody;
        private float lastDogStep;
        private bool dogStopped;
        private PlayableGraph attackGraph, reactionGraph;
        private AnimationClipPlayable attack, reaction;
        private AnimationClipPlayable collapse;
        private AnimationMixerPlayable attackBlend, reactionBlend;
        private PatrolLocomotion patrolDrive;
        private bool patrolDriveEnabled;
        private Transform victimHips;
        private Transform attackerHead;
        private Vector3 closeShotOrigin;
        private float captureFieldOfView;
        private static MidnightCaptureArt CaptureArt => Resources.Load<MidnightCaptureArt>("V34/CaptureArt");

        internal static void Equip(PatrolGuard guard)
        {
            if (!guard || guard.IsDog) return;
            var rig=guard.GetComponentInChildren<Animator>();
            if (!rig || !rig.isHuman) return;
            var grip=rig.GetBoneTransform(HumanBodyBones.RightHand);
            if (!grip || grip.Find("Gậy bảo vệ V32")) return;
            var art = CaptureArt;
            if (art && art.baton)
            {
                var prop = Instantiate(art.baton, grip, false);
                prop.name = "Gậy bảo vệ V32";
                // The prefab uses metre scale and its grip is the root.
                float scale = Mathf.Abs(grip.lossyScale.y);
                if (scale > .001f) prop.transform.localScale /= scale;
                prop.AddComponent<MidnightBatonGrip>().Bind(rig);
                return;
            }
            var baton=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            baton.name="Gậy bảo vệ V32";
            baton.transform.SetParent(grip,false);
            baton.transform.localPosition=new Vector3(.008f,-.137f,.027f);
            baton.transform.localRotation=Quaternion.Euler(9,0,83);
            baton.transform.localScale=new Vector3(.025f,.215f,.025f);
            baton.GetComponent<Collider>().enabled=false;
            Destroy(baton.GetComponent<Collider>());
            if (!batonSurface)
            {
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if (shader) batonSurface=new Material(shader){color=new Color(.063f,.055f,.047f)};
            }
            if (batonSurface) baton.GetComponent<Renderer>().sharedMaterial=batonSurface;
        }

        internal bool Begin(JourneySceneEntry area,PatrolGuard guard,Action complete)
        {
            if (resolve!=null || !area || !guard || !area.viewCamera) return false;
            var rig=guard.GetComponentInChildren<Animator>();
            if (!rig || (!rig.isHuman && !guard.IsDog)) return false;
            dog = guard.IsDog;
            if (!dog)
            {
                upper=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
                lower=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
                hand=rig.GetBoneTransform(HumanBodyBones.RightHand);
                if (!upper || !lower || !hand) return false;
            }
            if (!area.Gate.Acquire(this,false)) return false;
            entry=area;
            attacker=guard;
            resolve=complete;
            var victimRig = entry.player.GetComponentInChildren<Animator>();
            if (victimRig && victimRig.isHuman)
            {
                victimHips = victimRig.GetBoneTransform(HumanBodyBones.Hips);
                victimFace = new HUSEscape.Player.MinhAnFacialTrack(victimRig);
            }
            captureView = new MinhAnCaptureView(area.player.transform,guard.transform);
            Equip(guard);
            cameraView=entry.viewCamera;
            attacker.enabled=false;
            var actorDirection=entry.player.transform.position-attacker.transform.position;
            actorDirection.y=0;
            if (actorDirection.sqrMagnitude<.01f) actorDirection=attacker.transform.forward;
            float closing = Mathf.Clamp(actorDirection.magnitude - (dog ? .71f : .89f), 0f, .29f);
            if (closing > 0f && attacker.TryGetComponent<CharacterController>(out var controller) && controller.enabled)
                controller.Move(actorDirection.normalized * closing);
            attacker.transform.rotation=Quaternion.LookRotation(actorDirection);
            if (dog)
            {
                dogRig = rig;
                dogBody = guard.GetComponent<CharacterController>();
                patrolDrive = guard.GetComponentInChildren<PatrolLocomotion>();
                if (patrolDrive)
                {
                    patrolDriveEnabled = patrolDrive.enabled;
                    patrolDrive.enabled = false;
                }
                int run = Animator.StringToHash("Run");
                if (dogRig.HasState(0,run)) dogRig.CrossFadeInFixedTime(run,.13f);
            }
            cameraStart=cameraView.transform.position;
            cameraRotation=cameraView.transform.rotation;
            captureFieldOfView = cameraView.fieldOfView;
            if (SecurityRoute.CloseCapture && !dog)
            {
                attackerHead = rig.GetBoneTransform(HumanBodyBones.Head);
                var victimHead = victimRig && victimRig.isHuman ? victimRig.GetBoneTransform(HumanBodyBones.Head) : null;
                if (attackerHead && victimHead)
                {
                    // Cut to the space just in front of Minh An's face so his mesh cannot mask the swing.
                    Vector3 towardGuard = -actorDirection.normalized;
                    closeShotOrigin = victimHead.position + towardGuard * .24f + attacker.transform.right * .09f + Vector3.up * .04f;
                    Debug.Log("[V45.4.4 capture] Guard face close-up armed.");
                }
                else attackerHead = null;
            }
            var pivot=entry.player.transform.position+Vector3.up*.64f;
            cameraEnd=pivot+actorDirection.normalized*1.5f+Vector3.Cross(Vector3.up,actorDirection.normalized)*.65f;
            if (Physics.Linecast(pivot,cameraEnd,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(entry.player.transform))
                cameraEnd=Vector3.Lerp(pivot,hit.point,.75f);
            audioSource=gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake=false;
            var art = CaptureArt;
            if (!dog && art && art.swing && art.swing.humanMotion)
            {
                patrolDrive = guard.GetComponentInChildren<PatrolLocomotion>();
                if (patrolDrive)
                {
                    patrolDriveEnabled = patrolDrive.enabled;
                    patrolDrive.enabled = false;
                }
                strikeMask = new AvatarMask();
                for (int part = 0; part < (int)AvatarMaskBodyPart.LastBodyPart; part++)
                    strikeMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)part,false);
                strikeMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm,true);
                strikeMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers,true);
                attackGraph = StartMotion(rig, art.swing, out attack, out attackBlend,strikeMask);
            }
            if (art && art.cue) audioSource.PlayOneShot(art.cue, .29f);
            start=Time.unscaledTime;
            Debug.Log(dog ? "[V44.3 capture] Dog approach began." : "[V32 capture] Guard animation started.");
            return true;
        }

        private void LateUpdate()
        {
            if (resolve==null || !entry || !attacker) return;
            age=Time.unscaledTime-start;
            if (dog && dogBody && age < ImpactTime)
            {
                float distance = .32f * Ease(.14f, ImpactTime, age);
                Vector3 toward = Vector3.ProjectOnPlane(entry.player.transform.position - attacker.transform.position, Vector3.up);
                if (toward.sqrMagnitude > .20f)
                    dogBody.Move(toward.normalized * Mathf.Max(0,distance - lastDogStep));
                lastDogStep = distance;
            }
            else if (dog && dogRig && !dogStopped)
            {
                dogStopped = true;
                int idle = Animator.StringToHash("Idle");
                if (dogRig.HasState(0,idle)) dogRig.CrossFadeInFixedTime(idle,.18f);
            }
            bool deliberateSwing = SecurityRoute.CharacterPolish && !dog;
            float swingStart = deliberateSwing ? .53f : .43f;
            float windup = Ease(0,swingStart,age);
            float strike = Ease(swingStart,ImpactTime,age);
            Vector3 pull=attacker.transform.up*.8f-attacker.transform.forward*.39f+attacker.transform.right*.47f;
            Vector3 swing=attacker.transform.forward*.78f-attacker.transform.up*.22f-attacker.transform.right*.42f;
            Vector3 desired=dog ? Vector3.zero : Vector3.Slerp(lower.position-upper.position,pull,windup);
            desired=Vector3.Slerp(desired,swing,strike);
            if (attackGraph.IsValid())
            {
                float duration = attack.GetAnimationClip().length;
                float contact = duration * .46f;
                float take = age < ImpactTime ? contact * Mathf.Clamp01(age / ImpactTime) :
                    Mathf.Lerp(contact, duration * .82f, Mathf.Clamp01((age - ImpactTime) / .65f));
                float weight=Ease(0,.18f,age)*(1-Ease(.83f,1.30f,age));
                if (SecurityRoute.Revised)
                    weight=Ease(0,.26f,age)*(.88f+.12f*Ease(.37f,ImpactTime,age))*(1-Ease(.83f,1.38f,age));
                if (SecurityRoute.Survival)
                    weight *= Mathf.Lerp(.78f, 1f, Ease(.34f, ImpactTime, age));
                if (deliberateSwing)
                {
                    // Preserve the authored contact pose and give the backswing its own beat.
                    float ready = contact * .49f;
                    if (age < swingStart)
                        take = Mathf.Lerp(0,ready,Ease(.05f,swingStart,age));
                    else if (age < ImpactTime)
                        take = Mathf.Lerp(ready,contact,Mathf.Pow(Mathf.InverseLerp(swingStart,ImpactTime,age),1.28f));
                    else
                        take = Mathf.Lerp(contact,duration*.86f,Ease(ImpactTime,1.48f,age));
                    weight = Ease(.025f,.32f,age) * (1 - Ease(1.09f,1.57f,age));
                }
                Blend(attackGraph, attackBlend, attack, take,weight);
            }
            else if (!dog)
            {
                upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,desired)*upper.rotation;
                var wrist=Vector3.Slerp(attacker.transform.up*.86f+attacker.transform.forward*.54f,swing,strike);
                lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,wrist)*lower.rotation;
            }

            float frame=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.55f,age));
            var target=Vector3.Lerp(attacker.transform.position,entry.player.transform.position,.33f)
                +Vector3.up*(dog ? .35f : .59f);
            var pos=Vector3.Lerp(cameraStart,cameraEnd,frame);
            if (collapse.IsValid() && victimHips)
            {
                float follow = Ease(ImpactTime + .05f, ImpactTime + .87f, age);
                var body = victimHips.position + Vector3.up * .15f;
                target = Vector3.Lerp(target, body, follow * .74f);
                var retreat = Vector3.ProjectOnPlane(cameraEnd - target, Vector3.up).normalized;
                Vector3 widened = pos + (retreat * .72f + Vector3.up * .43f) * follow;
                if (!Physics.Linecast(body, widened, out var blocked, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || blocked.transform.IsChildOf(entry.player.transform))
                    pos = widened;
            }
            if (attackerHead)
            {
                float close = 1f - Ease(ImpactTime + .07f,ImpactTime + .46f,age);
                Vector3 face = attackerHead.position + Vector3.up * .055f;
                Vector3 closeCamera = closeShotOrigin;
                if (!ReduceEffects && age > ImpactTime)
                {
                    float sinceHit = age - ImpactTime;
                    closeCamera += attacker.transform.forward * (.07f * Mathf.Sin(sinceHit * 25f) * Mathf.Exp(-sinceHit * 12f));
                }
                target = Vector3.Lerp(target, face, close);
                pos = Vector3.Lerp(pos, closeCamera, close);
                frame = Mathf.Max(frame, close);
                cameraView.fieldOfView = Mathf.Lerp(captureFieldOfView, Mathf.Max(captureFieldOfView,67f), close);
            }
            if (!ReduceEffects && age>ImpactTime)
                pos+=cameraView.transform.right*(Mathf.Sin(age*55)*.040f*Mathf.Exp(-(age-ImpactTime)*10));
            pos = captureView.Resolve(target,pos);
            var sight = target-pos;
            if (sight.sqrMagnitude > .003f)
                cameraView.transform.SetPositionAndRotation(pos,Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(sight),frame));
            victimFace?.Pose(Time.unscaledTime,Time.unscaledDeltaTime,-1,-1,
                windup*(1-Ease(.9f,1.4f,age)),0,Ease(ImpactTime,ImpactTime+.16f,age),
                0,.76f,new Vector2(0,dog ? -.72f : .12f));

            if (!impact && age>=ImpactTime)
            {
                impact=true;
                var art = CaptureArt;
                var victim = entry.player.GetComponentInChildren<Animator>();
                if (art && art.reaction && art.reaction.humanMotion && victim && victim.isHuman)
                {
                    reactionGraph = StartMotion(victim, art.reaction, out reaction, out reactionBlend);
                    if (art.fall && art.fall.humanMotion)
                    {
                        collapse = AnimationClipPlayable.Create(reactionGraph, art.fall);
                        collapse.SetApplyFootIK(false);
                        collapse.SetSpeed(0);
                        reactionGraph.Connect(collapse, 0, reactionBlend, 2);
                    }
                }
                else if (entry.Gadgets && entry.Gadgets.Motion) entry.Gadgets.Motion.ReactCaught();
                if (!impactSound) impactSound=Resources.Load<AudioClip>("V32/GuardImpact");
                if (dog && HUSEscape.Audio.V40Sounds.Load("Dog_Bark") is AudioClip bark)
                    audioSource.PlayOneShot(bark,.57f);
                if (impactSound) audioSource.PlayOneShot(impactSound,dog ? .40f : deliberateSwing ? .80f : .72f);
                Debug.Log("[V32 capture] Impact and actor reaction.");
            }
            if (reactionGraph.IsValid())
            {
                float since = age - ImpactTime;
                if (collapse.IsValid())
                {
                    float fallWeight = Ease(.11f, .39f, since);
                    float impactWeight = Ease(0f, .075f, since) * (1 - fallWeight);
                    reaction.SetTime(Mathf.Min(since, reaction.GetAnimationClip().length * .84f));
                    collapse.SetTime(Mathf.Lerp(.18f, .96f, Ease(.13f, 1.35f, since)) * collapse.GetAnimationClip().length);
                    reactionBlend.SetInputWeight(0, 1 - fallWeight - impactWeight);
                    reactionBlend.SetInputWeight(1, impactWeight);
                    reactionBlend.SetInputWeight(2, fallWeight);
                    reactionGraph.Evaluate(Time.unscaledDeltaTime);
                }
                else Blend(reactionGraph, reactionBlend, reaction, Mathf.Min(since, reaction.GetAnimationClip().length * .84f),
                    Ease(0, .075f, since) * (1 - Ease(.32f, .64f, since)));
            }
            if (age<EndTime) return;
            var finish=resolve;
            resolve=null;
            if (attackerHead && cameraView) cameraView.fieldOfView = captureFieldOfView;
            entry.Gate.Release(this);
            finish();
            Debug.Log("[V32 capture] Game Over handed back to Journey.");
            Destroy(audioSource);
            Destroy(this);
        }

        private sealed class MinhAnCaptureView
        {
            private readonly Transform actor, attacker;
            private readonly RaycastHit[] hits = new RaycastHit[16];

            internal MinhAnCaptureView(Transform actor,Transform attacker)
            {
                this.actor=actor;
                this.attacker=attacker;
            }

            internal Vector3 Resolve(Vector3 origin,Vector3 destination)
            {
                Vector3 dir=destination-origin;
                float length=dir.magnitude;
                if (length<.01f) return destination;
                dir/=length;
                int count=Physics.SphereCastNonAlloc(origin,.18f,dir,hits,length,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    var obstacle=hits[i].transform;
                    if(obstacle && !obstacle.IsChildOf(actor) && !obstacle.IsChildOf(attacker))
                        length=Mathf.Min(length,Mathf.Max(.14f,hits[i].distance-.038f));
                }
                return origin+dir*length;
            }
        }

        private static PlayableGraph StartMotion(Animator actor, AnimationClip clip, out AnimationClipPlayable motion, out AnimationMixerPlayable fade, AvatarMask mask = null)
        {
            var graph = PlayableGraph.Create("Night watch / capture");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetApplyFootIK(false);
            motion.SetSpeed(0);
            fade = AnimationMixerPlayable.Create(graph, 3);
            var controller = actor.runtimeAnimatorController;
            if (controller) graph.Connect(AnimatorControllerPlayable.Create(graph, controller), 0, fade, 0);
            graph.Connect(motion, 0, fade, 1);
            var output = AnimationPlayableOutput.Create(graph, clip.name, actor);
            if (mask && controller)
            {
                var layer = AnimationLayerMixerPlayable.Create(graph,2);
                graph.Connect(AnimatorControllerPlayable.Create(graph,controller),0,layer,0);
                graph.Connect(fade,0,layer,1);
                layer.SetInputWeight(0,1);
                layer.SetInputWeight(1,1);
                layer.SetLayerMaskFromAvatarMask(1,mask);
                output.SetSourcePlayable(layer);
            }
            else output.SetSourcePlayable(fade);
            graph.Play();
            return graph;
        }

        private static float Ease(float first, float last, float at) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(first, last, at));

        private static void Blend(PlayableGraph graph, AnimationMixerPlayable mixer, AnimationClipPlayable motion,
            float time, float weight)
        {
            motion.SetTime(time);
            mixer.SetInputWeight(0, 1 - weight);
            mixer.SetInputWeight(1, weight);
            graph.Evaluate(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (attackerHead && cameraView) cameraView.fieldOfView = captureFieldOfView;
            if (attackGraph.IsValid()) attackGraph.Destroy();
            if (reactionGraph.IsValid()) reactionGraph.Destroy();
            if (patrolDrive) patrolDrive.enabled = patrolDriveEnabled;
            if (strikeMask) Destroy(strikeMask);
        }

        private void OnGUI()
        {
            if (resolve==null || Event.current.type!=EventType.Repaint) return;
            var color=GUI.color;
            if (!ReduceEffects && impact)
            {
                float alpha=.30f*Mathf.Exp(-(age-ImpactTime)*1.8f);
                GUI.color=new Color(.39f,.016f,.021f,alpha);
                if (!droplets) droplets=BuildDropletMask();
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),droplets,ScaleMode.StretchToFill,true);
            }
            GUI.color=new Color(0,0,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.68f,EndTime,age)));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=color;
        }

        private static Texture2D BuildDropletMask()
        {
            const int width=256, height=144;
            var pixels=new Color32[width*height];
            var random=new System.Random(33);
            for (int drop=0;drop<29;drop++)
            {
                int lane=drop%3;
                float centerX=(float)(lane==0 ? random.NextDouble()*.25 : lane==1 ? .78+random.NextDouble()*.22 : random.NextDouble());
                float centerY=(float)(lane==2 ? random.NextDouble()*.17 : .12+random.NextDouble()*.78);
                float size=(float)(.004+random.NextDouble()*random.NextDouble()*.055);
                int xMin=Mathf.Max(0,Mathf.FloorToInt((centerX-size)*width));
                int xMax=Mathf.Min(width-1,Mathf.CeilToInt((centerX+size)*width));
                int yMin=Mathf.Max(0,Mathf.FloorToInt((centerY-2.3f*size)*height));
                int yMax=Mathf.Min(height-1,Mathf.CeilToInt((centerY+1.3f*size)*height));
                for (int y=yMin;y<=yMax;y++)
                    for (int x=xMin;x<=xMax;x++)
                    {
                        float dx=(x/(float)width-centerX)/size, dy=(y/(float)height-centerY)/size;
                        float uneven=1+.22f*Mathf.Sin(dx*11+dy*7+drop);
                        float distance=dx*dx + dy*dy*(dy<0 ?.26f:.7f);
                        if (distance<=uneven)
                        {
                            byte alpha=(byte)(Mathf.Clamp01((uneven-distance)*2.5f)*220);
                            int i=y*width+x;
                            pixels[i]=new Color32(255,255,255,(byte)Mathf.Max(alpha,pixels[i].a));
                        }
                    }
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            texture.SetPixels32(pixels); texture.Apply(false,true);
            return texture;
        }

        private void OnDisable()
        {
            if (resolve==null) return;
            resolve=null;
            if (entry && entry.player && entry.Gate) entry.Gate.Release(this);
            if (attacker) attacker.enabled=true;
        }
    }
}

