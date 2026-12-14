using UnityEngine;

namespace HUSEscape.World
{
    public sealed class T3Station : MonoBehaviour
    {
        public enum Role { Card, Gadget, Cameras, ServerButton, StairTerminal, Breaker, Archive, Information }
        public Role role;
        public int index;
        public string label;
        [TextArea] public string body;
        public bool Pickup => role == Role.Gadget || role == Role.Card;
        public bool Available(T3Expansion expansion)
        {
            int stage = expansion.Stage;
            return role switch
            {
                Role.Gadget => index >= 3,
                Role.Card => stage == 0 && expansion.entry.quests.IsComplete,
                Role.Cameras => stage == 1,
                Role.ServerButton => stage == 2,
                Role.StairTerminal => stage == 3,
                Role.Breaker => stage == 4,
                Role.Archive => stage == 5,
                _ => true
            };
        }
    }
}
