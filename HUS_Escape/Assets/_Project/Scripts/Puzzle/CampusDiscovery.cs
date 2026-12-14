using HUSEscape.World;
using UnityEngine;

namespace HUSEscape.Quests
{
    /// <summary>Small scene-local exploration point using the same quest facts and input gate.</summary>
    public sealed class CampusDiscovery : MonoBehaviour
    {
        public JourneySceneEntry entry;
        public string fact;
        public string description;
        public bool automatic;
        [SerializeField] private bool alsoSurveysCourtyard;
        public float radius = 2.5f;
        private bool Available => entry && entry.player && entry.quests && entry.quests.CampusActive &&
            entry.Session != null && !entry.Session.IsLoading && entry.Gate && !entry.Gate.IsBlocked &&
            entry.player.TryGetComponent<InventoryUI>(out var inventory) && !inventory.IsOpen &&
            (transform.position - entry.player.transform.position).sqrMagnitude < radius * radius;

        private bool CanRead => Available && InteractionSelection.IsNearest(this, entry.player.transform,
            point => !point.automatic && point.entry == entry && point.Available, false);

        private void Update()
        {
            if (automatic)
            {
                if (Available) entry.quests.Signal(fact);
                return;
            }
            if (!entry || !entry.player || !entry.Gate || !entry.Gate.PlayerPressed("Interact") || !CanRead) return;
            if (alsoSurveysCourtyard) entry.quests.Signal("campus:courtyard");
            entry.quests.Signal(fact);
        }

        private void OnGUI()
        {
            if (automatic || !CanRead) return;
            string text = alsoSurveysCourtyard && !entry.quests.HasObserved("campus:courtyard")
                ? "E — Khảo sát sân trường và đọc sơ đồ Campus" : "E — " + description;
            if (UIInteractionPrompt.Show(this, text, entry.ui.Presentation, entry.player.transform)) return;
            GUI.Box(new Rect(Screen.width * .25f, Screen.height * .84f, Screen.width * .5f, 55), text);
        }
    }
}
