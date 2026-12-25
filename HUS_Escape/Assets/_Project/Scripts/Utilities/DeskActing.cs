using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Blocking for the desk performance. Targets are measured against the chair, desk and keyboard.</summary>
    internal sealed class DeskActing
    {
        private readonly Transform actor, hips, spine, chest, head;
        private readonly Limb leftArm, rightArm, leftLeg, rightLeg;
        private readonly Transform[] bones;
        private readonly Quaternion[] rest;
        private readonly HandTyping leftTyping, rightTyping;
        private readonly Vector3 hipLocal;
        private readonly Vector3 initialHeadLocal;

        public DeskActing(Animator animator)
        {
            actor=animator.transform;
            hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            spine=animator.GetBoneTransform(HumanBodyBones.Spine);
            chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            head=animator.GetBoneTransform(HumanBodyBones.Head);
            hipLocal=hips.localPosition;
            initialHeadLocal=actor.InverseTransformPoint(head.position);
            leftArm=new Limb(animator,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand);
            rightArm=new Limb(animator,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand);
            leftLeg=new Limb(animator,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot);
            rightLeg=new Limb(animator,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot);
            bones=new[] { hips, spine, chest, head, leftArm.upper, leftArm.lower, leftArm.tip,
                rightArm.upper, rightArm.lower, rightArm.tip, leftLeg.upper, leftLeg.lower, leftLeg.tip,
                rightLeg.upper, rightLeg.lower, rightLeg.tip };
            leftTyping=new HandTyping(animator,true);
            rightTyping=new HandTyping(animator,false);
            rest=System.Array.ConvertAll(bones,b=>b ? b.localRotation : Quaternion.identity);
        }

        public Transform RightHand => rightArm.tip;
        public void Pose(float time,float standing,Vector3 desk,float asleep,Vector3 phone,Vector3 bag)
        {
            for (int i=0; i<bones.Length; i++) if (bones[i]) bones[i].localRotation=rest[i];
            leftTyping.Reset(); rightTyping.Reset();
            hips.localPosition=hipLocal;
            Vector3 f=actor.forward, right=actor.right, floor=actor.position;
            floor.y=desk.y;
            var neutral=hips.position;
            Vector3 seat=new(floor.x,desk.y+.50f,floor.z);
            hips.position=Vector3.Lerp(seat + f * (.025f+.045f*asleep),neutral,standing);
            float wake=Ease(time,71.9f,73.8f)*(1-Ease(time,75,76.5f));
            float inspect=Ease(time,75,77.2f)*(1-Ease(time,83.8f,85.0f));
            float reachBag=Ease(time,98.7f,100.0f)*(1-Ease(time,102,105));
            float breathing=Mathf.Sin(time*2.3f)*1.8f;
            float fatigue=Ease(time,57,59)*(1-Ease(time,60.8f,63));
            float startle=Ease(time,69.8f,70.25f)*(1-Ease(time,70.6f,72.2f));
            float leaning=(1-standing)*(14 + 24*asleep + 7*fatigue - 12*startle + 8*wake + breathing);
            spine.rotation=Quaternion.AngleAxis(leaning*.69f,right)*spine.rotation;
            if (chest) chest.rotation=Quaternion.AngleAxis(leaning*.43f,right)*chest.rotation;
            head.rotation=Quaternion.AngleAxis(asleep*10 + 13*inspect - 10*(1-asleep)*(1-standing),right)*head.rotation;
            head.rotation=Quaternion.AngleAxis(asleep*12,actor.forward)*head.rotation;
            if (asleep>.001f) hips.position+=Vector3.up*(Mathf.Clamp(desk.y+.995f-head.position.y,-.055f,.085f)*asleep);
            float look=Ease(time,19,20)*(1-Ease(time,26,27)) - Ease(time,31,33)*(1-Ease(time,41,44));
            head.rotation=Quaternion.AngleAxis(31*look+startle*18 + 19*Ease(time,81,82)*(1-Ease(time,86,87)),Vector3.up)*head.rotation;

            Vector3 kneePole=floor + f*.75f + Vector3.up*.39f;
            float footForward=(1-standing)*.32f;
            leftLeg.Reach(floor+f*footForward-right*.16f+Vector3.up*.085f,kneePole-right*.16f);
            rightLeg.Reach(floor+f*(footForward-.06f)-right*-.17f+Vector3.up*.085f,kneePole+right*.17f);

            var keyCenter=desk+new Vector3(0,.960f,-.39f);
            float typing=(1-asleep)*(1-standing)*(1-fatigue)*(1-Mathf.Abs(look)*.86f)*(1-startle);
            if (time>57.4f) typing=0;
            Vector3 leftKey=keyCenter + new Vector3(-.088f+.022f*Mathf.Sin(time*19),.012f*Mathf.Sin(time*23),.025f*Mathf.Cos(time*12));
            Vector3 rightKey=keyCenter + new Vector3(.088f+.022f*Mathf.Sin(time*17),.014f*Mathf.Sin(time*29),.024f*Mathf.Sin(time*10));
            Vector3 leftRest=hips.position-right*.23f+f*.32f+Vector3.up*.085f;
            Vector3 rightRest=hips.position+right*.23f+f*.31f+Vector3.up*.08f;
            Vector3 leftTarget=Vector3.Lerp(leftRest,leftKey,typing*(1-standing));
            Vector3 rightTarget=Vector3.Lerp(rightRest,rightKey,typing*(1-standing));
            // The desk near edge supports crossed forearms. The eyes settle above the upper sleeve.
            leftTarget=Vector3.Lerp(leftTarget,desk+new Vector3(.12f,.967f,-.46f),asleep);
            leftTarget=Vector3.Lerp(leftTarget,keyCenter+new Vector3(-.32f,.004f,-.10f),
                Ease(time,60.0f,61.55f)*(1-Ease(time,61.65f,62.4f)));
            rightTarget=Vector3.Lerp(rightTarget,desk+new Vector3(-.08f,.989f,-.40f),asleep);
            Vector3 eye=head.position + f*.087f + right*.044f - Vector3.up*.045f;
            rightTarget=Vector3.Lerp(rightTarget,eye,Mathf.Max(fatigue,wake)*.93f);
            rightTarget=Vector3.Lerp(rightTarget,phone,Ease(time,74.3f,75.25f)*(1-Ease(time,75.25f,76.3f)));
            rightTarget=Vector3.Lerp(rightTarget,head.position+f*.33f+right*.15f-Vector3.up*.22f,inspect);
            leftTarget=Vector3.Lerp(leftTarget,floor-right*.28f+Vector3.up*(initialHeadLocal.y*.52f),standing);
            rightTarget=Vector3.Lerp(rightTarget,floor+right*.28f+Vector3.up*(initialHeadLocal.y*.52f),standing);
            rightTarget=Vector3.Lerp(rightTarget,bag,reachBag);
            leftArm.Reach(leftTarget,hips.position-right*.52f-Vector3.up*.08f);
            rightArm.Reach(rightTarget,hips.position+right*.52f-Vector3.up*.08f);
            leftTyping.Pose(time,typing,asleep,f);
            rightTyping.Pose(time+.115f,typing,asleep,f);
        }

        private static float Ease(float time,float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,time));

        private sealed class HandTyping
        {
            private readonly Transform grip, middle, thumb;
            private readonly Transform[] digits;
            private readonly Quaternion[] neutral;
            public HandTyping(Animator actor,bool left)
            {
                grip=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                middle=actor.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
                thumb=actor.GetBoneTransform(left?HumanBodyBones.LeftThumbProximal:HumanBodyBones.RightThumbProximal);
                var start=left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal;
                digits=new Transform[12];
                for (int i=0;i<digits.Length;i++) digits[i]=actor.GetBoneTransform(start+i);
                neutral=System.Array.ConvertAll(digits,t=>t?t.localRotation:Quaternion.identity);
            }
            public void Reset()
            {
                for (int i=0;i<digits.Length;i++) if (digits[i]) digits[i].localRotation=neutral[i];
            }
            public void Pose(float time,float weight,float asleep,Vector3 forward)
            {
                if (!grip || !middle || !thumb || weight+asleep<.01f) return;
                var pointing=(middle.position-grip.position).normalized;
                var thumbDirection=(thumb.position-grip.position).normalized;
                var normal=Vector3.Cross(pointing,thumbDirection).normalized;
                if (Vector3.Dot(normal,Vector3.up)<0) normal=-normal;
                var facing=Quaternion.FromToRotation(pointing,forward);
                var align=Quaternion.FromToRotation(facing*normal,Vector3.up)*facing;
                grip.rotation=Quaternion.Slerp(grip.rotation,align*grip.rotation, Mathf.Clamp01(weight*.90f+asleep*.42f));
                for (int i=0;i<digits.Length;i++)
                {
                    var finger=digits[i];
                    var next=(i%3!=2)?digits[i+1]:null;
                    if (!finger||!next) continue;
                    float bend=Mathf.Clamp01((.23f+.13f*Mathf.Sin(time*21+i*1.29f))*weight+asleep*.20f);
                    var current=next.position-finger.position;
                    var down=Vector3.Slerp(current,Vector3.down,bend);
                    finger.rotation=Quaternion.FromToRotation(current,down)*finger.rotation;
                }
            }
        }

        private sealed class Limb
        {
            public readonly Transform upper, lower, tip;
            public Limb(Animator model,HumanBodyBones first,HumanBodyBones second,HumanBodyBones end)
            {
                upper=model.GetBoneTransform(first);
                lower=model.GetBoneTransform(second);
                tip=model.GetBoneTransform(end);
            }
            public void Reach(Vector3 target,Vector3 pole)
            {
                if (!upper || !lower || !tip) return;
                Vector3 start=upper.position;
                float segmentA=Vector3.Distance(start,lower.position),segmentB=Vector3.Distance(lower.position,tip.position);
                Vector3 axis=target-start;
                float m=axis.magnitude;
                if (m<.001f || segmentA<.001f || segmentB<.001f) return;
                axis/=m;
                m=Mathf.Clamp(m,Mathf.Abs(segmentA-segmentB)+.001f,segmentA+segmentB-.001f);
                var bend=Vector3.ProjectOnPlane(pole-start,axis).normalized;
                if (bend.sqrMagnitude<.5f) return;
                float along=(segmentA*segmentA-segmentB*segmentB+m*m)/(2*m);
                float height=Mathf.Sqrt(Mathf.Max(0,segmentA*segmentA-along*along));
                Vector3 joint=start+axis*along+bend*height;
                upper.rotation=Quaternion.FromToRotation(lower.position-start,joint-start)*upper.rotation;
                lower.rotation=Quaternion.FromToRotation(tip.position-lower.position,start+axis*m-lower.position)*lower.rotation;
            }
        }
    }
}
