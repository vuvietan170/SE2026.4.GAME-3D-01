using System.IO;
using System.Linq;
using HUSEscape.UI;
using HUSEscape.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static partial class V38Production
{
    public static void FinishV42()
    {
        V22T3Environment.LoadPrefabs();
        foreach (string area in Areas)
        {
            var scene = Open(area);
            var before = Snapshot(scene);
            var root = scene.GetRootGameObjects().Single(g=>g.name=="V42 architectural bays and practical lighting").transform;
            if (area=="Floor01")
            {
                var finish=Finish40Material("V42 corridor rail enamel",new Color(.31f,.34f,.31f),.29f,.04f);
                for (int level=2; level<=3; level++)
                {
                    float floor=level==2 ? 5.4f : 10.8f;
                    var walls=All<BoxCollider>(scene).Where(c=>c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger &&
                        c.bounds.min.y>floor-.23f && c.bounds.min.y<floor+.75f && c.bounds.size.y is > 2f and < 5.65f &&
                        (c.bounds.size.x < .42f && c.bounds.size.z is > 3.2f and < 23f ||
                        c.bounds.size.z < .42f && c.bounds.size.x is > 3.2f and < 23f) &&
                        !c.name.Contains("Stair",System.StringComparison.OrdinalIgnoreCase))
                        .OrderBy(c=>c.bounds.center.x).ThenBy(c=>c.bounds.center.z).Take(8).ToArray();
                    foreach(var wall in walls)
                    {
                        var b=wall.bounds;
                        bool alongZ=b.size.x<b.size.z;
                        float span=alongZ?b.size.z:b.size.x;
                        var cross=alongZ?Vector3.right:Vector3.forward;
                        float depth=alongZ?b.extents.x:b.extents.z;
                        foreach(int sign in new[]{-1,1})
                        {
                            var p=new Vector3(b.center.x,b.min.y+Mathf.Min(2.64f,b.size.y-.17f),b.center.z)+cross*(depth+.049f)*sign;
                            Coat40(Mount("WallHalfPanel",root,"Service way high lintel",p,
                                new Vector3(span-.17f,level==2?.19f:.25f,.106f),alongZ?Side:Quaternion.identity),finish);
                        }
                    }
                    Debug.Log($"[V42 finish] Floor {level}: {walls.Length} supported wall sections.");
                }
                var film=All<MidnightCinematic>(scene).Single();
                var kept=All<Light>(scene).Where(l=>l.shadows!=LightShadows.None && l.enabled && l.gameObject.activeInHierarchy);
                foreach(var lamp in kept.Where(l=>l.type==LightType.Point).OrderByDescending(l=>l.range).Skip(1))
                    lamp.shadows=LightShadows.None;
                if(film.labFill) film.labFill.shadows=LightShadows.None;
                if(film.windowLight != null) foreach(var light in film.windowLight)
                    if(light) light.shadows=LightShadows.None;
            }
            foreach(var hud in All<GameplayHUDView>(scene))
            {
                var serialized=new SerializedObject(hud);
                var text=serialized.FindProperty("objectiveText").objectReferenceValue as Text;
                if (text)
                {
                    text.fontSize=Mathf.Min(text.fontSize,27);
                    if(text.transform.parent is RectTransform card && card.sizeDelta.x>425)
                        card.sizeDelta=new Vector2(425,card.sizeDelta.y);
                    if(text.transform.parent.TryGetComponent(out Image bg))
                        bg.color=new Color(.050f,.061f,.059f,.91f);
                }
                var prompt=serialized.FindProperty("promptPanel").objectReferenceValue as GameObject;
                if(prompt && prompt.TryGetComponent(out Image image))
                    image.color=new Color(.057f,.065f,.063f,.90f);
            }
            Check38_1(scene,before);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        }
    }
}
