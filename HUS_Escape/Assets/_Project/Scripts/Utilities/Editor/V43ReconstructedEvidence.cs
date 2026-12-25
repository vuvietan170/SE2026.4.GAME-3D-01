using System;
using System.IO;
using System.Linq;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class V38Production
{
    private readonly struct CampusReview43
    {
        internal readonly string Name,Area;
        internal readonly Vector3 Screen,Aim;
        internal readonly float Fov;
        internal CampusReview43(string name,string area,Vector3 screen,Vector3 aim,float fov)
        { Name=name; Area=area; Screen=screen; Aim=aim; Fov=fov; }
    }

    public static void ReviewReconstructed43()
    {
        var arguments=Environment.GetCommandLineArgs();
        string evidence=arguments[Array.IndexOf(arguments,"-hus-v43-review")+1];
        var cases=new CampusReview43[]
        {
            new("T3_frontage","Campus",new(-9,2.31f,12.6f),new(0,4.2f,0),66),
            new("Campus_square","Campus",new(-8.3f,2.19f,20.8f),new(1.3f,1.65f,37f),63),
            new("Campus_gate","Campus",new(-14.20f,2.02f,51.2f),new(-12.0f,2.81f,63.1f),64),
            new("Parking","Campus",new(7.84f,1.83f,32.37f),new(8.2f,1.61f,38.2f),66),
            new("Canteen","Campus",new(16.25f,1.84f,31.44f),new(19.42f,1.49f,36.7f),65),
            new("T1_corridor","Floor01",new(-1.9f,1.80f,39.7f),new(-1.45f,2.11f,56),62),
            new("A101","Floor01",new(8.7f,1.81f,17f),new(21f,1.80f,18.3f),62),
            new("A102","Floor01",new(9f,1.81f,35f),new(20.8f,1.65f,38f),62),
            new("LAB","Floor01",new(9.05f,1.81f,49.9f),new(19f,1.90f,55.4f),62),
            new("T2_security","Floor01",new(-17.2f,6.95f,67f),new(-35f,7.26f,67.6f),64),
            new("T3_data","Floor01",new(-38.4f,12.64f,89f),new(-40.3f,12.42f,95f),63),
            new("Stair12","Floor01",new(-5.41f,2.34f,68.22f),new(-12.15f,4.75f,67.32f),63),
            new("Stair23","Floor01",new(-37.5f,7.34f,76.17f),new(-37.2f,10.63f,85.31f),63),
            new("Office","TrainingOffice",new(.91f,1.84f,7.9f),new(-1.12f,1.89f,14.21f),65),
            new("Office_waiting","TrainingOffice",new(2.43f,1.73f,5.87f),new(6.67f,1.34f,12.12f),64)
        };

        bool afterOnly=arguments.Contains("-hus-v43-after-only");
        foreach(bool baseline in afterOnly?new[]{false}:new[]{true,false})
        {
            var folder=Path.Combine(evidence,baseline?"BeforeViews":"NewViews");
            Directory.CreateDirectory(folder);
            foreach(var area in cases.Select(entry=>entry.Area).Distinct())
            {
                var scene=baseline
                    ? EditorSceneManager.OpenScene("Assets/V43ReconstructionTemporaryReview/"+area+"_Prototype.unity")
                    : Open(area);
                foreach(var review in cases.Where(entry=>entry.Area==area && (!afterOnly || area!="Floor01")))
                    SaveCamera(folder,review.Name,review.Screen,review.Aim,review.Fov);
                if(area=="Floor01")
                {
                    var film=All<MidnightCinematic>(scene).Single();
                    film.campusSet.gameObject.SetActive(true);
                    film.sun.enabled=true;
                    film.sun.shadows=LightShadows.Soft;
                    RenderSettings.ambientMode=AmbientMode.Flat;
                    RenderSettings.ambientLight=new Color(.32f,.31f,.268f);
                    SaveCamera(folder,"Campus_1730",new Vector3(-19.75f,184.70f,29.9f),
                        new Vector3(3.06f,181.89f,37.72f),63f);
                }
            }
        }
        Debug.Log("[V43 reconstruction] Same-coordinate camera review saved without modifying the staged or original scene files.");
    }
}

