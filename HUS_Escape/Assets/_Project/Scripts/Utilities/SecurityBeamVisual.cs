using UnityEngine;
using UnityEngine.Rendering;

namespace HUSEscape.World
{
    /// <summary>Draws an emissive beam along the hazard's original physics proxy.</summary>
    public sealed class SecurityBeamVisual : MonoBehaviour
    {
        public T3Hazard hazard;
        public LineRenderer beam;
        public Vector3 localFrom;
        public Vector3 localTo;
        private MaterialPropertyBlock properties;
        private Material previous;
        private static readonly int BeamColor = Shader.PropertyToID("_BeamColor");

        private void LateUpdate()
        {
            if (!hazard || !hazard.surface || !beam) return;
            var phase = hazard.surface.sharedMaterial;
            if (phase != previous)
            {
                previous = phase;
                Color color = phase == hazard.safe ? new Color(.07f,.38f,.28f) :
                    phase == hazard.warning ? new Color(1.4f,.50f,.06f) : new Color(2.05f,.15f,.06f);
                properties ??= new MaterialPropertyBlock();
                properties.SetColor(BeamColor,color);
                beam.SetPropertyBlock(properties);
            }
            Transform source = hazard.surface.transform;
            beam.SetPosition(0,source.TransformPoint(localFrom));
            beam.SetPosition(1,source.TransformPoint(localTo));
        }
    }
}
