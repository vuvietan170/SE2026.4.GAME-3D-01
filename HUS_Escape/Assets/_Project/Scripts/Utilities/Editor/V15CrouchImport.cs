using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Retargets two downloaded 100STYLE GLB takes without importing their mesh or textures.</summary>
internal static class V15CrouchImport
{
    [Serializable] private sealed class Document
    {
        public Node[] nodes;
        public Skin[] skins;
        public Motion[] animations;
        public Accessor[] accessors;
        public BufferView[] bufferViews;
    }
    [Serializable] private sealed class Node
    {
        public string name;
        public int[] children;
        public float[] rotation, translation, scale;
    }
    [Serializable] private sealed class Skin { public int[] joints; public int inverseBindMatrices; }
    [Serializable] private sealed class Motion { public Sampler[] samplers; public Channel[] channels; }
    [Serializable] private sealed class Sampler { public int input, output; public string interpolation; }
    [Serializable] private sealed class Channel { public int sampler; public Target target; }
    [Serializable] private sealed class Target { public int node; public string path; }
    [Serializable] private sealed class Accessor
    {
        public int bufferView, byteOffset, componentType, count;
        public string type;
    }
    [Serializable] private sealed class BufferView { public int byteOffset, byteStride; }
    private sealed class Track
    {
        public Transform joint;
        public bool rotation;
        public float[] times, values;
    }
    private static readonly Matrix4x4 FlipX = Matrix4x4.Scale(new Vector3(-1,1,1));

    internal static AnimationClip Import(string file,string output)
    {
        using var input=new BinaryReader(File.OpenRead(file));
        if(input.ReadUInt32()!=0x46546c67 || input.ReadUInt32()!=2) throw new InvalidDataException("Expected GLB 2: "+file);
        input.ReadUInt32();
        int jsonSize=input.ReadInt32();
        if(input.ReadUInt32()!=0x4e4f534a) throw new InvalidDataException("Expected a JSON chunk: "+file);
        var model=JsonUtility.FromJson<Document>(Encoding.UTF8.GetString(input.ReadBytes(jsonSize)));
        int bytes=input.ReadInt32();
        if(input.ReadUInt32()!=0x004e4942) throw new InvalidDataException("Expected a binary chunk: "+file);
        var data=input.ReadBytes(bytes);
        if(data.Length!=bytes || model.animations.Length!=1) throw new InvalidDataException("Invalid animation data: "+file);

        float[] Read(int index,int width,string type)
        {
            var accessor=model.accessors[index];
            if(accessor.componentType!=5126||accessor.type!=type)
                throw new InvalidDataException("Only float animation tracks and bind matrices are supported.");
            var view=model.bufferViews[accessor.bufferView];
            int stride=view.byteStride==0?width*sizeof(float):view.byteStride;
            var result=new float[accessor.count*width];
            for(int i=0;i<accessor.count;i++)
                Buffer.BlockCopy(data,view.byteOffset+accessor.byteOffset+i*stride,result,i*width*sizeof(float),width*sizeof(float));
            return result;
        }

        var owner=new GameObject("Temporary 100STYLE Humanoid conversion");
        var joints=model.nodes.Select(n=>new GameObject(n.name).transform).ToArray();
        Avatar avatar=null;
        try
        {
            foreach(var joint in joints) joint.SetParent(owner.transform,false);
            for(int i=0;i<joints.Length;i++)
                foreach(int c in model.nodes[i].children??Array.Empty<int>()) joints[c].SetParent(joints[i],false);
            var skin=model.skins[0];
            var values=Read(skin.inverseBindMatrices,16,"MAT4");
            var bindWorld=new Dictionary<Transform,Matrix4x4>();
            for(int i=0;i<skin.joints.Length;i++)
            {
                var inverse=Matrix4x4.zero;
                for(int cell=0;cell<16;cell++) inverse[cell%4,cell/4]=values[i*16+cell];
                bindWorld[joints[skin.joints[i]]]=FlipX*inverse.inverse*FlipX;
            }

            // Build from the mesh bind pose. The GLB node rotations already contain
            // the opening crouch frame and would produce a distorted Humanoid rest pose.
            foreach(var joint in joints.OrderBy(Depth))
            {
                int i=Array.IndexOf(joints,joint);
                var n=model.nodes[i];
                if(bindWorld.TryGetValue(joint,out var world))
                {
                    var local=joint.parent.worldToLocalMatrix*world;
                    joint.localPosition=local.GetColumn(3);
                    joint.localRotation=local.rotation;
                    joint.localScale=local.lossyScale;
                }
                else
                {
                    if(n.translation!=null) joint.localPosition=Position(n.translation,0);
                    if(n.rotation!=null) joint.localRotation=Rotation(n.rotation,0);
                    if(n.scale!=null) joint.localScale=new Vector3(n.scale[0],n.scale[1],n.scale[2]);
                }
            }

            avatar=AvatarBuilder.BuildHumanAvatar(owner,new HumanDescription {
                human=MapBones(), skeleton=owner.GetComponentsInChildren<Transform>().Select(j=>new SkeletonBone{
                    name=j.name, position=j.localPosition, rotation=j.localRotation, scale=j.localScale
                }).ToArray(), armStretch=.05f,legStretch=.05f,upperArmTwist=.5f,lowerArmTwist=.5f,
                upperLegTwist=.5f,lowerLegTwist=.5f
            });
            if(!avatar||!avatar.isHuman||!avatar.isValid) throw new InvalidDataException("Invalid 100STYLE Humanoid bind pose: "+file);
            var motion=model.animations[0];
            var tracks=motion.channels.Select(channel=>{
                var sampler=motion.samplers[channel.sampler];
                bool rotation=channel.target.path=="rotation";
                if(!rotation&&channel.target.path!="translation" || sampler.interpolation!="LINEAR")
                    throw new InvalidDataException("Unexpected GLB animation interpolation or target.");
                return new Track {
                    joint=joints[channel.target.node],rotation=rotation,
                    times=Read(sampler.input,1,"SCALAR"),values=Read(sampler.output,rotation?4:3,rotation?"VEC4":"VEC3")
                };
            }).ToArray();

            using var handler=new HumanPoseHandler(avatar,owner.transform);
            return Bake(handler,tracks,output);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(owner);
            if(avatar)UnityEngine.Object.DestroyImmediate(avatar);
        }
    }

    private static AnimationClip Bake(HumanPoseHandler handler,Track[] tracks,string output)
    {
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
        bool fresh=!clip;
        if(fresh)clip=new AnimationClip { name=Path.GetFileNameWithoutExtension(output),frameRate=30 };
        float duration=tracks.Max(t=>t.times[^1]);
        int frames=Mathf.CeilToInt(duration*30);
        var palette=HumanTrait.MuscleName.Concat(new[]{"RootT.x","RootT.y","RootT.z","RootQ.x","RootQ.y","RootQ.z","RootQ.w"}).ToArray();
        var channels=palette.Select(_=>new Keyframe[frames+1]).ToArray();
        var pose=new HumanPose();
        for(int i=0;i<=frames;i++)
        {
            float time=duration*i/frames;
            foreach(var t in tracks)
            {
                int next=Array.BinarySearch(t.times,time);
                if(next<0)next=~next;
                int prev=Mathf.Clamp(next-1,0,t.times.Length-1);
                next=Mathf.Min(next,t.times.Length-1);
                float u=Mathf.InverseLerp(t.times[prev],t.times[next],time);
                if(t.rotation)t.joint.localRotation=Quaternion.Slerp(Rotation(t.values,prev*4),Rotation(t.values,next*4),u);
                else t.joint.localPosition=Vector3.Lerp(Position(t.values,prev*3),Position(t.values,next*3),u);
            }
            handler.GetHumanPose(ref pose);
            int m=pose.muscles.Length;
            for(int j=0;j<m;j++)
            {
                string muscle=palette[j];
                float value=pose.muscles[j];
                if(muscle.EndsWith("Upper Leg Front-Back"))value*=.78f;
                else if(muscle.EndsWith("Lower Leg Stretch"))value*=.82f;
                else if(muscle.EndsWith("Upper Leg In-Out"))value=Mathf.Clamp(value,-.12f,.12f);
                channels[j][i]=new Keyframe(time,value);
            }
            channels[m][i]=new Keyframe(time,0);
            channels[m+1][i]=new Keyframe(time,pose.bodyPosition.y+.022f);
            channels[m+2][i]=new Keyframe(time,0);
            // Leave steering to the CharacterController and retain the authored
            // forward weight shift so the upper body follows the bent knees.
            Vector3 forward=pose.bodyRotation*Vector3.forward;
            Vector3 heading=Vector3.ProjectOnPlane(forward,Vector3.up);
            var tilt=heading.sqrMagnitude>.01f
                ? (Quaternion.Inverse(Quaternion.LookRotation(heading))*pose.bodyRotation).eulerAngles
                : Vector3.zero;
            Quaternion body=Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0,tilt.x),0,13),0,
                Mathf.Clamp(Mathf.DeltaAngle(0,tilt.z),-3,3));
            for(int j=0;j<4;j++)channels[m+3+j][i]=new Keyframe(time,body[j]);
        }
        for(int i=0;i<palette.Length;i++)
        {
            var curve=new AnimationCurve(channels[i]);
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),palette[i]),curve);
        }
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=settings.loopBlend=settings.loopBlendPositionY=settings.loopBlendPositionXZ=settings.loopBlendOrientation=true;
        settings.keepOriginalPositionY=true;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        if(fresh)AssetDatabase.CreateAsset(clip,output);else EditorUtility.SetDirty(clip);
        if(!clip.humanMotion)throw new InvalidDataException("Converted clip has no Humanoid animation: "+output);
        Debug.Log(FormattableString.Invariant($"[V15 crouch] {clip.name}: {duration:F3}s, {frames+1} frames, {tracks.Length} tracks"));
        return clip;
    }

    private static int Depth(Transform node)
    {
        int value=0;
        while(node.parent){value++;node=node.parent;}
        return value;
    }

    private static Vector3 Position(float[] v,int i)=>new(-v[i],v[i+1],v[i+2]);
    private static Quaternion Rotation(float[] v,int i)=>new(v[i],-v[i+1],-v[i+2],v[i+3]);

    private static HumanBone[] MapBones()
    {
        var map=new List<(string,string)> {
            ("Hips","pelvis"),("Spine","spine_01"),("Chest","spine_02"),("UpperChest","spine_03"),
            ("Neck","neck_01"),("Head","Head")
        };
        foreach(string side in new[]{"Left","Right"})
        {
            string suffix=side=="Left"?"_l":"_r";
            foreach(var pair in new[]{("Shoulder","clavicle"),("UpperArm","upperarm"),("LowerArm","lowerarm"),("Hand","hand"),
                ("UpperLeg","thigh"),("LowerLeg","calf"),("Foot","foot"),("Toes","ball")})
                map.Add((side+pair.Item1,pair.Item2+suffix));
            foreach(var finger in new[]{("Thumb","thumb"),("Index","index"),("Middle","middle"),("Ring","ring"),("Little","pinky")})
                for(int i=0;i<3;i++)map.Add((side+" "+finger.Item1+" "+new[]{"Proximal","Intermediate","Distal"}[i],
                    finger.Item2+"_0"+(i+1)+suffix));
        }
        return map.Select(x=>new HumanBone{humanName=x.Item1,boneName=x.Item2,limit=new HumanLimit{useDefaultValues=true}}).ToArray();
    }
}
