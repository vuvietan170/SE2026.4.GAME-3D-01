using UnityEngine;

namespace HUSEscape.World
{
    public sealed class MidnightCaptureArt : ScriptableObject
    {
        public GameObject baton;
        public Material batonMaterial;
        public AnimationClip swing, reaction, fall;
        public AudioClip cue;
    }
}
