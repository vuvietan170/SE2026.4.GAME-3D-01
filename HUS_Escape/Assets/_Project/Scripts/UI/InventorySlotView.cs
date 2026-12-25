using UnityEngine;
using UnityEngine.EventSystems;

namespace HUSEscape.UI
{
    /// <summary>Routes hover and keyboard selection to a scene-owned view; never changes inventory.</summary>
    public sealed class InventorySlotView : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [SerializeField] private GameplayHUDView owner;
        [SerializeField] private int index;
        /// <summary>Shows details using the same path for mouse hover and keyboard selection.</summary>
        public void OnPointerEnter(PointerEventData data) { if (owner != null) owner.SelectSlot(index); }
        /// <summary>Shows the selected slot's details.</summary>
        public void OnSelect(BaseEventData data) { if (owner != null) owner.SelectSlot(index); }
    }
}
