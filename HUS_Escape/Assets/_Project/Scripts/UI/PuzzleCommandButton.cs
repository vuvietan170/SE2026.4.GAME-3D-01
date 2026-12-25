using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    /// <summary>Pointer intent; Enter is owned by the existing gameplay UI command adapter.</summary>
    public sealed class PuzzleCommandButton : Button
    {
        [SerializeField] private PuzzleModalView owner;
        [SerializeField] private PuzzleCommand command;
        [SerializeField] private int argument;
        public override void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable() && owner != null) owner.Request(command, argument);
        }
        /// <summary>Prevents UI/Submit also clicking a focused digit while GameplayUI/Submit confirms.</summary>
        public override void OnSubmit(BaseEventData data)
        {
            if (command == PuzzleCommand.Close && IsActive() && IsInteractable() && owner != null && owner.CloseOnSubmit)
                owner.Request(command, argument);
        }
    }
}
