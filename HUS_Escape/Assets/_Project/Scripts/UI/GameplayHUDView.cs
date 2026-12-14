using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HUSEscape.UI
{
    /// <summary>Presentation-only inventory snapshot. Item identity is supplied by the existing adapter.</summary>
    public struct InventorySlotData
    {
        public string Id, Name, Description;
        public Color IconColor;
    }

    /// <summary>Scene-owned uGUI view; no Quest, Inventory, Journey or Save implementation dependency.</summary>
    public sealed class GameplayHUDView : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private GameObject hud, inventoryPanel, journalPanel, promptPanel, noticePanel, stealthPanel;
        [SerializeField] private Text objectiveText, noticeText, promptText, stealthText, inventoryCount, itemName, itemDescription, journalObjective, journalText;
        [SerializeField] private Image stealthBackground;
        [SerializeField] private Button progressButton, inventoryClose, journalClose;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private Text[] slotNames;
        [SerializeField] private KeyIconGraphic[] slotIcons;
        [SerializeField] private ScrollRect journalScroll;
        [SerializeField] private PuzzleModalView puzzle;
        [SerializeField] private ApplicationPanel application;
        public ApplicationPanel Application => application;
        /// <summary>Gets the explicitly bound scene-local puzzle presentation.</summary>
        public PuzzleModalView Puzzle => puzzle;
        private readonly InventorySlotData[] items = new InventorySlotData[12];
        private int selected, promptFrame = -100;
        private Component promptOwner;
        private bool canOfferPrompts;
        private float promptDistance;
        public event Action ProgressRequested, InventoryCloseRequested, JournalCloseRequested;
        /// <summary>Gets the currently displayed objective for diagnostics and focused tests.</summary>
        public string Objective => objectiveText != null ? objectiveText.text : "";
        /// <summary>Gets the only visible prompt string.</summary>
        public string Prompt => promptPanel != null && promptPanel.activeSelf ? promptText.text : "";
        /// <summary>Gets the immutable slot count of this view.</summary>
        public int SlotCount => slotButtons != null ? slotButtons.Length : 0;
        /// <summary>Gets whether the inventory presentation is open.</summary>
        public bool InventoryVisible => inventoryPanel != null && inventoryPanel.activeSelf;
        /// <summary>Gets whether the journal presentation is open.</summary>
        public bool JournalVisible => journalPanel != null && journalPanel.activeSelf;

        private void OnEnable()
        {
            progressButton.onClick.AddListener(RequestProgress);
            inventoryClose.onClick.AddListener(RequestInventoryClose);
            journalClose.onClick.AddListener(RequestJournalClose);
        }
        private void OnDisable()
        {
            progressButton.onClick.RemoveListener(RequestProgress);
            inventoryClose.onClick.RemoveListener(RequestInventoryClose);
            journalClose.onClick.RemoveListener(RequestJournalClose);
            ClearSelection();
        }
        private void RequestProgress() => ProgressRequested?.Invoke();
        private void RequestInventoryClose() => InventoryCloseRequested?.Invoke();
        private void RequestJournalClose() => JournalCloseRequested?.Invoke();

        /// <summary>Updates HUD presentation without changing quest progression.</summary>
        public void SetHud(string objective, string notification, bool visible, bool progressAvailable)
        {
            hud.SetActive(visible); objectiveText.text = UIDisplayText.Format(objective);
            noticeText.text = UIDisplayText.Format(notification); noticePanel.SetActive(visible && !string.IsNullOrEmpty(notification));
            stealthPanel.SetActive(visible && !string.IsNullOrEmpty(stealthText.text));
            progressButton.interactable = progressAvailable; canOfferPrompts = visible && progressAvailable;
            if (!canOfferPrompts) { promptPanel.SetActive(false); promptFrame = -100; }
        }
        /// <summary>Updates only a visible slot; null/empty identity represents an empty slot.</summary>
        public void SetSlot(int index, InventorySlotData data)
        {
            if (index < 0 || index >= items.Length) return;
            items[index] = data;
            bool occupied = !string.IsNullOrEmpty(data.Id);
            slotNames[index].text = occupied ? data.Name : "Trống";
            slotNames[index].color = occupied ? theme.primaryText : theme.secondaryText;
            slotIcons[index].enabled = occupied; slotIcons[index].color = data.IconColor;
            if (selected == index) SelectSlot(index);
        }
        /// <summary>Shows selection details, without using or consuming an item.</summary>
        public void SelectSlot(int index)
        {
            if (index < 0 || index >= items.Length) return;
            selected = index;
            itemName.text = string.IsNullOrEmpty(items[index].Id) ? "Ô trống" : items[index].Name;
            itemDescription.text = string.IsNullOrEmpty(items[index].Id) ? "Vật phẩm nhặt được sẽ xuất hiện trong túi đồ." : items[index].Description;
        }
        /// <summary>Shows/hides inventory; pause authority remains with InventoryUI.</summary>
        public void SetInventory(bool visible, int count)
        {
            bool opening = visible && !inventoryPanel.activeSelf;
            inventoryPanel.SetActive(visible); inventoryCount.text = "Vật phẩm: " + count + "/12";
            if (opening) { selected = 0; SelectSlot(0); eventSystem.SetSelectedGameObject(slotButtons[0].gameObject); }
            else if (!visible && !JournalVisible && (puzzle == null || !puzzle.IsOpen) && (application == null || !application.IsOpen)) ClearSelection();
        }
        /// <summary>Shows/hides journal using already-authorized display strings from the quest adapter.</summary>
        public void SetJournal(bool visible, string objective, string entries)
        {
            bool opening = visible && !journalPanel.activeSelf;
            journalPanel.SetActive(visible);
            journalObjective.text = UIDisplayText.Format(objective); journalText.text = UIDisplayText.Format(entries);
            if (opening) { journalScroll.verticalNormalizedPosition = 1; eventSystem.SetSelectedGameObject(journalClose.gameObject); }
            else if (!visible && !InventoryVisible && (puzzle == null || !puzzle.IsOpen) && (application == null || !application.IsOpen)) ClearSelection();
        }
        /// <summary>Updates scene-local stealth feedback; state and detection remain AI-owned.</summary>
        public void SetStealth(string message, int severity)
        {
            stealthPanel.SetActive(hud.activeSelf && !string.IsNullOrEmpty(message)); stealthText.text = message ?? "";
            stealthBackground.color = severity >= 2 ? theme.danger : severity == 1 ? Color.Lerp(theme.panel, theme.accent, .35f) : theme.panel;
        }
        /// <summary>Arbitrates display only among already-eligible prompts, never interaction commands.</summary>
        public void OfferPrompt(Component owner, string text, float distance)
        {
            if (!canOfferPrompts || owner == null || string.IsNullOrEmpty(text)) return;
            if (promptFrame == Time.frameCount && promptOwner != null &&
                (distance > promptDistance || (Mathf.Approximately(distance, promptDistance) && owner.GetEntityId().CompareTo(promptOwner.GetEntityId()) > 0))) return;
            promptFrame = Time.frameCount; promptOwner = owner; promptDistance = distance;
            promptText.text = UIDisplayText.Format(text); promptPanel.SetActive(true);
        }
        private void LateUpdate()
        {
            if (Time.frameCount - promptFrame > 1) promptPanel.SetActive(false);
            if (!JournalVisible) return;
            var module = eventSystem.currentInputModule as InputSystemUIInputModule;
            if (module != null && module.move != null && module.move.action != null)
                journalScroll.verticalNormalizedPosition = Mathf.Clamp01(journalScroll.verticalNormalizedPosition + module.move.action.ReadValue<Vector2>().y * Time.unscaledDeltaTime * .8f);
        }
        private void ClearSelection()
        {
            var current = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (current != null && current.transform.IsChildOf(transform)) eventSystem.SetSelectedGameObject(null);
        }
    }
}
