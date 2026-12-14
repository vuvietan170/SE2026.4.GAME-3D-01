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
        private const float ImpactTime=.58f, EndTime=2.08f;
        private static AudioClip impactSound;
        private static Texture2D droplets;
        private static Material batonSurface;
        private Camera cameraView;
        private PlayableGraph attackGraph, reactionGraph;
        private AnimationClipPlayable attack, reaction;
        private AnimationClipPlayable collapse;
        private AnimationMixerPlayable attackBlend, reactionBlend;
        private PatrolLocomotion patrolDrive;
        private bool patrolDriveEnabled;
        private Transform victimHips;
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
            if (!rig || !rig.isHuman) return false;
            upper=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            lower=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            hand=rig.GetBoneTransform(HumanBodyBones.RightHand);
            if (!upper || !lower || !hand || !area.Gate.Acquire(this,false)) return false;
            entry=area;
            attacker=guard;
            resolve=complete;
            var victimRig = entry.player.GetComponentInChildren<Animator>();
            if (victimRig && victimRig.isHuman) victimHips = victimRig.GetBoneTransform(HumanBodyBones.Hips);
            Equip(guard);
            cameraView=entry.viewCamera;
            attacker.enabled=false;
            var actorDirection=entry.player.transform.position-attacker.transform.position;
            actorDirection.y=0;
            if (actorDirection.sqrMagnitude<.01f) actorDirection=attacker.transform.forward;
            float closing = Mathf.Clamp(actorDirection.magnitude - .89f, 0f, .32f);
            if (closing > 0f && attacker.TryGetComponent<CharacterController>(out var controller) && controller.enabled)
                controller.Move(actorDirection.normalized * closing);
            attacker.transform.rotation=Quaternion.LookRotation(actorDirection);
            cameraStart=cameraView.transform.position;
            cameraRotation=cameraView.transform.rotation;
            var pivot=entry.player.transform.position+Vector3.up*.64f;
            cameraEnd=pivot+actorDirection.normalized*1.5f+Vector3.Cross(Vector3.up,actorDirection.normalized)*.65f;
            if (Physics.Linecast(pivot,cameraEnd,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(entry.player.transform))
                cameraEnd=Vector3.Lerp(pivot,hit.point,.75f);
            audioSource=gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake=false;
            var art = CaptureArt;
            if (art && art.swing && art.swing.humanMotion)
            {
                patrolDrive = guard.GetComponentInChildren<PatrolLocomotion>();
                if (patrolDrive)
                {
                    patrolDriveEnabled = patrolDrive.enabled;
                    patrolDrive.enabled = false;
                }
                attackGraph = StartMotion(rig, art.swing, out attack, out attackBlend);
            }
            if (art && art.cue) audioSource.PlayOneShot(art.cue, .29f);
            start=Time.unscaledTime;
            Debug.Log("[V32 capture] Guard animation started.");
            return true;
        }

        private void LateUpdate()
        {
            if (resolve==null || !entry || !attacker) return;
            age=Time.unscaledTime-start;
            float windup=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.43f,age));
            float strike=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.73f,age));
            Vector3 pull=attacker.transform.up*.8f-attacker.transform.forward*.39f+attacker.transform.right*.47f;
            Vector3 swing=attacker.transform.forward*.78f-attacker.transform.up*.22f-attacker.transform.right*.42f;
            Vector3 desired=Vector3.Slerp(lower.position-upper.position,pull,windup);
            desired=Vector3.Slerp(desired,swing,strike);
            if (attackGraph.IsValid())
            {
                float duration = attack.GetAnimationClip().length;
                float contact = duration * .46f;
                float take = age < ImpactTime ? contact * Mathf.Clamp01(age / ImpactTime) :
                    Mathf.Lerp(contact, duration * .82f, Mathf.Clamp01((age - ImpactTime) / .65f));
                Blend(attackGraph, attackBlend, attack, take, Ease(0, .18f, age) * (1 - Ease(.83f, 1.30f, age)));
            }
            else
            {
                upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,desired)*upper.rotation;
                var wrist=Vector3.Slerp(attacker.transform.up*.86f+attacker.transform.forward*.54f,swing,strike);
                lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,wrist)*lower.rotation;
            }

            float frame=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.55f,age));
            var target=attacker.transform.position+Vector3.up*.63f;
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
            if (!ReduceEffects && age>ImpactTime)
                pos+=cameraView.transform.right*(Mathf.Sin(age*65)*.071f*Mathf.Exp(-(age-ImpactTime)*10));
            cameraView.transform.SetPositionAndRotation(pos,Quaternion.Slerp(cameraRotation,Quaternion.LookRotation(target-pos),frame));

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
                if (impactSound) audioSource.PlayOneShot(impactSound,.72f);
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
            entry.Gate.Release(this);
            finish();
            Debug.Log("[V32 capture] Game Over handed back to Journey.");
            Destroy(audioSource);
            Destroy(this);
        }

        private static PlayableGraph StartMotion(Animator actor, AnimationClip clip, out AnimationClipPlayable motion, out AnimationMixerPlayable fade)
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
            AnimationPlayableOutput.Create(graph, clip.name, actor).SetSourcePlayable(fade);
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
            if (attackGraph.IsValid()) attackGraph.Destroy();
            if (reactionGraph.IsValid()) reactionGraph.Destroy();
            if (patrolDrive) patrolDrive.enabled = patrolDriveEnabled;
        }

        private void OnGUI()
        {
            if (resolve==null || Event.current.type!=EventType.Repaint) return;
            var color=GUI.color;
            if (!ReduceEffects && impact)
            {
                float alpha=.78f*Mathf.Exp(-(age-ImpactTime)*1.8f);
                GUI.color=new Color(.39f,.016f,.021f,alpha);
                if (!droplets) droplets=BuildDropletMask();
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),droplets,ScaleMode.StretchToFill,true);
            }
            GUI.color=new Color(0,0,0,Mathf.InverseLerp(1,EndTime,age));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=color;
        }

        private static Texture2D BuildDropletMask()
        {
            const int width=256, height=144;
            var pixels=new Color32[width*height];
            var random=new System.Random(33);
            for (int drop=0;drop<74;drop++)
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
            if (entry && entry.Gate) entry.Gate.Release(this);
            if (attacker) attacker.enabled=true;
        }
    }
}

