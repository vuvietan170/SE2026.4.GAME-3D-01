using UnityEngine;
using UnityEngine.Rendering;

namespace HUSEscape.World
{
    public sealed class OpeningLabLook : MonoBehaviour
    {
        [SerializeField] private Renderer[] workstationScreens;
        [SerializeField] private Volume nightGrade;
        private MaterialPropertyBlock[] restored;
        private MaterialPropertyBlock working;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");

        internal void Present(float age,float darkness)
        {
            if (nightGrade) nightGrade.weight=darkness;
            if (workstationScreens == null || age < 12f) return;
            if (restored == null)
            {
                restored = new MaterialPropertyBlock[workstationScreens.Length];
                working = new MaterialPropertyBlock();
                for(int i=0;i<workstationScreens.Length;i++)
                {
                    if(!workstationScreens[i]) continue;
                    restored[i]=new MaterialPropertyBlock();
                    workstationScreens[i].GetPropertyBlock(restored[i]);
                }
            }
            for(int i=0;i<workstationScreens.Length;i++)
            {
                var renderer=workstationScreens[i];
                if(!renderer) continue;
                renderer.GetPropertyBlock(working);
                var active=i%2==0?new Color(.14f,.27f,.31f):new Color(.21f,.24f,.17f);
                float closing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(47f+i%4*2f,57f+i%4*2f,age));
                var standby=i==0 && darkness>.92f?new Color(.028f,.068f,.088f):Color.black;
                working.SetColor(Emission,Color.Lerp(active,standby,closing));
                working.SetColor(Tint,Color.Lerp(active*.62f,new Color(.021f,.033f,.038f),closing));
                renderer.SetPropertyBlock(working);
            }
        }

        internal void Restore()
        {
            if(nightGrade) nightGrade.weight=1f;
            if(restored==null)return;
            for(int i=0;i<workstationScreens.Length;i++)
                if(workstationScreens[i]) workstationScreens[i].SetPropertyBlock(restored[i]);
            restored=null;
        }

        private void OnDisable()=>Restore();
    }
}

