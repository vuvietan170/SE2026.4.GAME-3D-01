using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HUSEscape.AI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

internal static class V451BNavigationAuthor
{
    private const string Root="Assets/_Project/Resources/SecurityV451B";
    internal static void Prepare(bool polish = false, bool classroomFix = false, bool refresh = true)
    {
        if (!refresh && AssetDatabase.LoadAssetAtPath<NavMeshData>(Root + "/T3Navigation454A.asset")) return;
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Floor01_Prototype.unity",OpenSceneMode.Single);
        var robot=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<T3SecurityRobot>(true)).Single();
        var asset = Root + (classroomFix ? "/T3Navigation454A.asset" : polish ? "/T3Navigation453.asset" : "/T3Navigation.asset");
        if (polish) SecurityV453.PreparePassageArt(robot.expansion, classroomFix);
        var settings=NavMesh.GetSettingsByIndex(0);
        settings.agentRadius=.30f;
        settings.agentHeight=1.74f;
        settings.agentClimb=.37f;
        settings.agentSlope=47;
        settings.overrideVoxelSize=true;
        settings.voxelSize=.12f;
        Bounds extents=new Bounds(new Vector3(-11,7.6f,56),new Vector3(84,19,117));
        var sources=new List<NavMeshBuildSource>();
        Physics.SyncTransforms();
        NavMeshBuilder.CollectSources(extents,~(1<<2),NavMeshCollectGeometry.PhysicsColliders,0,
            new List<NavMeshBuildMarkup>(),sources);
        sources.RemoveAll(source=>source.component is Collider c &&
            (c.isTrigger || c.attachedRigidbody || c is CharacterController ||
            c.GetComponentInParent<PatrolGuard>() || c.GetComponentInParent<T3SecurityRobot>() ||
                c.GetComponentInParent<MidnightEvent>() || c.GetComponentInParent<DoorInteraction>() ||
                InGate(c,robot.expansion.floor2Gate) || InGate(c,robot.expansion.floor3Gate) ||
                InGate(c,robot.expansion.sequenceGate)));
        if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/_Project/Resources","SecurityV451B");
        var mesh=AssetDatabase.LoadAssetAtPath<NavMeshData>(asset);
        if (!mesh)
        {
            mesh=NavMeshBuilder.BuildNavMeshData(settings,sources,extents,Vector3.zero,Quaternion.identity);
            if (!mesh) throw new IOException("Could not build robot navigation.");
            AssetDatabase.CreateAsset(mesh,asset);
        }
        else if (!NavMeshBuilder.UpdateNavMeshData(mesh,settings,sources,extents))
            throw new IOException("Could not refresh robot navigation.");
        AssetDatabase.SaveAssets();

        var preview=NavMesh.AddNavMeshData(mesh);
        try
        {
            var start=robot.transform.position;
            bool upper=NavMesh.SamplePosition(start,out var home,1.65f,NavMesh.AllAreas);
            var marks=robot.expansion.checkpoints;
            var stairs=SecurityStairs.Find(robot.expansion);
            if (stairs.Length!=2) throw new InvalidDataException("Expected both authored stair ramps.");
            Debug.Log($"[V45.1B nav] robot sampled={upper}; ramp routes={stairs.Length}; "
                + $"warehouse→upper landing={Connect(home.position,stairs[1].High,upper)}; "
                + $"between stairs={Connect(stairs[1].Low,stairs[0].High,true)}; "
                + $"lower landing→floor 1={Connect(stairs[0].Low,marks[0].position,true)}");
        }
        finally { preview.Remove(); }
    }

    private static bool InGate(Collider collider,GameObject gate) =>
        gate && collider.transform.IsChildOf(gate.transform);

    private static NavMeshPathStatus Connect(Vector3 from, Vector3 to,bool ready)
    {
        var path=new NavMeshPath();
        if (!ready || !NavMesh.SamplePosition(from,out var a,1.65f,NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(to,out var b,1.65f,NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)) return NavMeshPathStatus.PathInvalid;
        return path.status;
    }
}
