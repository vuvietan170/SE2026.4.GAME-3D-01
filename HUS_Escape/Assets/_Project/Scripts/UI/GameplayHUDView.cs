using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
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
        private CanvasGroup objectiveGroup, noticeGroup;
        private Text keyBadge, equipmentText, meterLabel, pillText, pickupMark;
        private string currentPrompt;
        private bool highlightPickup;
        private RawImage equipmentIcon;
        private Image staminaFill, staminaTrack, batteryFill, breathRing;
        private readonly Image[] dangerEdges = new Image[2];
        private float objectiveUntil, noticeUntil;
        private int severity, campusSeverity;
        private bool hidden;
        private float fatigue;
        private int selected, promptFrame = -100;
        private Component promptOwner;
        private bool canOfferPrompts;
        private string currentObjective, currentNotice;
        private float promptDistance;
        public event Action ProgressRequested, InventoryCloseRequested, JournalCloseRequested;
        /// <summary>Gets the currently displayed objective for diagnostics and focused tests.</summary>
        public string Objective => objectiveText != null ? objectiveText.text : "";
        /// <summary>Gets the only visible prompt string.</summary>
        public string Prompt => promptPanel != null && promptPanel.activeSelf ? currentPrompt : "";
        /// <summary>Gets the immutable slot count of this view.</summary>
        public int SlotCount => slotButtons != null ? slotButtons.Length : 0;
        /// <summary>Gets whether the inventory presentation is open.</summary>
        public bool InventoryVisible => inventoryPanel != null && inventoryPanel.activeSelf;
        /// <summary>Gets whether the journal presentation is open.</summary>
        public bool JournalVisible => journalPanel != null && journalPanel.activeSelf;

        private void OnEnable()
        {
            if (!objectiveGroup && theme && hud && objectiveText && promptPanel)
                StyleHUD();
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

        private bool keepObjectiveReadable;
        public void IncreaseObjectiveContrast(bool persistent = false)
        {
            keepObjectiveReadable = persistent;
            if (!objectiveText || !objectiveText.transform.parent.TryGetComponent(out Image background)) return;
            var shade=background.color;
            shade.a=.68f;
            background.color=shade;
        }

        /// <summary>Updates HUD presentation without changing quest progression.</summary>
        public void SetHud(string objective, string notification, bool visible, bool progressAvailable)
        {
            hud.SetActive(visible);
            if (currentObjective != objective)
            {
                currentObjective = objective;
                objectiveText.text = UIDisplayText.Format(objective);
                objectiveUntil = Time.unscaledTime + 6f;
            }
            if (currentNotice != notification)
            {
                currentNotice = notification;
                noticeText.text = UIDisplayText.Format(notification);
                noticeUntil = Time.unscaledTime + 3.8f;
            }
            noticePanel.SetActive(visible && !string.IsNullOrEmpty(noticeText.text) && Time.unscaledTime < noticeUntil + .42f);
            stealthPanel.SetActive(visible && campusSeverity > 0 && !string.IsNullOrEmpty(stealthText.text));
            progressButton.interactable = progressAvailable; canOfferPrompts = visible && progressAvailable;
            if (!canOfferPrompts) { promptPanel.SetActive(false); promptFrame = -100; }
        }
        /// <summary>Updates only a visible slot; null/empty identity represents an empty slot.</summary>
        public void SetSlot(int index, InventorySlotData data)
        {
            if (index < 0 || index >= items.Length) return;
            items[index] = data;
            bool occupied = !string.IsNullOrEmpty(data.Id);
            slotNames[index].text = occupied ? UIDisplayText.Format(data.Name) + "  ×1" : "Trống";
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
            campusSeverity = severity;
            stealthPanel.SetActive(hud.activeSelf && !string.IsNullOrEmpty(message) && severity > 0);
            stealthText.text = message ?? "";
            stealthText.color = severity >= 2 ? CinematicUIArt.Danger : CinematicUIArt.Amber;
            stealthBackground.color = new Color(.035f,.049f,.064f,.7f);
        }
        /// <summary>Arbitrates display only among already-eligible prompts, never interaction commands.</summary>
        public void OfferPrompt(Component owner, string text, float distance, bool pickup = false)
        {
            if (!canOfferPrompts || owner == null || string.IsNullOrEmpty(text)) return;
            if (promptFrame == Time.frameCount && promptOwner != null &&
                (distance > promptDistance || (Mathf.Approximately(distance, promptDistance) && owner.GetEntityId().CompareTo(promptOwner.GetEntityId()) > 0))) return;
            promptFrame = Time.frameCount; promptOwner = owner; promptDistance = distance;
            string formatted = UIDisplayText.Format(text);
            currentPrompt = formatted;
            highlightPickup = pickup;
            int separator = formatted.IndexOf(" — ", StringComparison.Ordinal);
            bool shortcut = separator > 0 && separator <= 5 && keyBadge;
            if (keyBadge) keyBadge.text = shortcut ? formatted.Substring(0, separator) : "";
            promptText.text = shortcut ? formatted.Substring(separator + 3) : formatted;
            promptPanel.SetActive(true);
        }
        private void LateUpdate()
        {
            if (Time.frameCount - promptFrame > 1) promptPanel.SetActive(false);
            if (objectiveGroup)
            {
                var keyboard = Keyboard.current;
                bool recalling = keyboard != null && keyboard.tabKey.wasPressedThisFrame
                    && canOfferPrompts && !InventoryVisible;
                if (recalling) objectiveUntil = Time.unscaledTime + 6f;
                Fade(objectiveGroup, Time.unscaledTime < objectiveUntil ? 1 : keepObjectiveReadable ? .83f : .12f);
                Fade(noticeGroup, Time.unscaledTime < noticeUntil ? 1 : 0);
                if (pickupMark)
                {
                    pickupMark.enabled = false;
                    var eye = highlightPickup && promptPanel.activeSelf && promptOwner ? Camera.main : null;
                    if (eye)
                    {
                        Vector3 screen = eye.WorldToScreenPoint(promptOwner.transform.position + Vector3.up * .12f);
                        var parent = (RectTransform)pickupMark.transform.parent;
                        if (screen.z > 0 && eye.pixelRect.Contains(screen) &&
                            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,null,out var point))
                        {
                            pickupMark.enabled = true;
                            pickupMark.rectTransform.localPosition = point;
                            pickupMark.color = new Color(.62f,.84f,.91f,.61f+.13f*Mathf.Sin(Time.unscaledTime*3f));
                        }
                    }
                }
                Color edge = severity >= 2
                    ? new Color(.38f,.045f,.075f,.38f + .09f * Mathf.Sin(Time.unscaledTime * 3))
                    : new Color(.10f,.26f,.31f, Mathf.Clamp01(fatigue) * .34f);
                foreach (var img in dangerEdges) img.color = Color.Lerp(img.color, edge, Time.unscaledDeltaTime * 5);
            }
            if (!JournalVisible) return;
            var module = eventSystem.currentInputModule as InputSystemUIInputModule;
            if (module != null && module.move != null && module.move.action != null)
                journalScroll.verticalNormalizedPosition = Mathf.Clamp01(journalScroll.verticalNormalizedPosition + module.move.action.ReadValue<Vector2>().y * Time.unscaledDeltaTime * .8f);
        }
        public void ShowToast(string message)
        {
            noticeText.text = UIDisplayText.Format(message);
            noticeUntil = Time.unscaledTime + 3.2f;
        }

        public void SetEquipment(float stamina, bool sprinting, bool isHidden, bool holdingBreath, int battery,
            int spares, string equipment, int quantity, int shortcut, Texture icon, float awareness)
        {
            if (!pillText) return;
            hidden = isHidden;
            severity = Mathf.Max(campusSeverity, awareness >= 3f ? 2 : awareness >= 1f ? 1 : 0);
            fatigue = 1f - Mathf.Clamp01(stamina / 32f);
            pillText.color = hidden ? CinematicUIArt.Ice : severity >= 2 ? CinematicUIArt.Danger
                : severity == 1 ? CinematicUIArt.Amber : CinematicUIArt.Ivory;
            string status = hidden ? "ĐANG NẤP" : severity >= 2 ? "TRUY ĐUỔI"
                : awareness >= 2 ? "MẤT DẤU" : severity == 1 ? "NGHI NGỜ" : "";
            pillText.text = status;
            bool showMeter = hidden || sprinting || stamina < 99.5f;
            staminaTrack.gameObject.SetActive(showMeter);
            meterLabel.gameObject.SetActive(showMeter);
            meterLabel.text = hidden ? (holdingBreath ? "Đang nín thở" : "Shift · Nín thở   A/D · Nhìn qua khe") : "Thể lực";
            float reserve = hidden ? Mathf.InverseLerp(8f,100f,stamina) : Mathf.Clamp01(stamina / 100f);
            staminaFill.rectTransform.anchorMax = new Vector2(reserve,1);
            staminaFill.color = reserve < .25f ? CinematicUIArt.Danger : CinematicUIArt.Ice;
            breathRing.transform.parent.gameObject.SetActive(holdingBreath);
            if (holdingBreath)
            {
                breathRing.fillAmount = reserve;
                breathRing.color = staminaFill.color;
            }
            batteryFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(battery / 100f), 1);
            equipmentText.text = string.IsNullOrEmpty(equipment)
                ? $"Đèn pin {battery}%   ·   {spares} pin"
                : $"Đèn pin {battery}%   ·   {spares} pin\n[{shortcut}]  {equipment}  ×{quantity}";
            equipmentIcon.texture = icon;
            equipmentIcon.enabled = icon != null;
        }

        private static void Fade(CanvasGroup group, float target)
        { if (group) group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 2.9f); }

        private void StyleHUD()
        {
            var top = new Vector2(0,1);
            var card = (RectTransform)objectiveText.transform.parent;
            CinematicUIArt.Place(card, top, new Vector2(37,-40), new Vector2(518,148));
            if (card.TryGetComponent(out Image background))
            { background.sprite = CinematicUIArt.Falloff; background.type = Image.Type.Simple; background.color = new Color(.024f,.044f,.057f,.43f); }
            objectiveGroup = card.gameObject.AddComponent<CanvasGroup>();
            noticeGroup = noticePanel.AddComponent<CanvasGroup>();
            if (noticePanel.TryGetComponent(out Image noticeSurface))
            { noticeSurface.sprite = CinematicUIArt.Falloff; noticeSurface.type = Image.Type.Simple; noticeSurface.color = new Color(.04f,.07f,.09f,.57f); }
            CinematicUIArt.Place((RectTransform)noticePanel.transform, top, new Vector2(38,-195), new Vector2(478,66));
            foreach (var text in card.GetComponentsInChildren<Text>(true))
            {
                text.fontSize = text == objectiveText ? 25 : 17;
                text.color = text == objectiveText ? CinematicUIArt.Ivory : CinematicUIArt.Ice;
                CinematicUIArt.AddShadow(text);
                if (text.name.Contains("Hint")) text.text = "Tab · Xem mục tiêu    J · Nhật ký";
            }
            CinematicUIArt.Place(objectiveText.rectTransform,top,new Vector2(16,-38),new Vector2(478,79));
            progressButton.gameObject.SetActive(false);
            pickupMark = CinematicUIArt.Label(CinematicUIArt.Rect(hud.transform,"Eligible pickup indicator",Vector2.one*.5f,Vector2.zero,new Vector2(22,24)),theme.bodyFont,17,CinematicUIArt.Ice,TextAnchor.MiddleCenter);
            pickupMark.text = "◇";
            pickupMark.enabled = false;
            CinematicUIArt.Place((RectTransform)promptPanel.transform,new Vector2(.5f,0),new Vector2(0,118),new Vector2(568,54));
            if (promptPanel.TryGetComponent(out Image promptBackground))
            { promptBackground.sprite = CinematicUIArt.Falloff; promptBackground.type = Image.Type.Simple; promptBackground.color = new Color(.024f,.045f,.059f,.78f); }
            CinematicUIArt.Place(promptText.rectTransform,new Vector2(0,.5f),new Vector2(66,0),new Vector2(486,48));
            promptText.fontSize = 23;
            promptText.alignment = TextAnchor.MiddleLeft;
            CinematicUIArt.AddShadow(promptText);
            keyBadge = CinematicUIArt.Label(CinematicUIArt.Rect(promptPanel.transform,"Input key",new Vector2(0,.5f),new Vector2(13,0),new Vector2(40,38)),theme.headingFont,21,CinematicUIArt.Ice,TextAnchor.MiddleCenter);
            CinematicUIArt.Image(CinematicUIArt.Rect(promptPanel.transform,"Prompt rule",new Vector2(0,0),Vector2.zero,new Vector2(515,1)),new Color(.39f,.68f,.73f,.58f),CinematicUIArt.Falloff);
            CinematicUIArt.Place((RectTransform)stealthPanel.transform,new Vector2(.5f,1),new Vector2(0,-45),new Vector2(365,50));
            stealthText.fontSize = 22;
            stealthText.alignment = TextAnchor.MiddleCenter;
            CinematicUIArt.AddShadow(stealthText);
            stealthBackground.sprite = CinematicUIArt.Falloff;
            stealthBackground.type = Image.Type.Simple;
            var bottom = new Vector2(1,0);
            var cluster = CinematicUIArt.Rect(hud.transform,"Equipment and stealth",bottom,new Vector2(-45,41),new Vector2(320,138));
            equipmentText = CinematicUIArt.Label(CinematicUIArt.Rect(cluster,"Selected equipment",bottom,new Vector2(0,4),new Vector2(272,55)),theme.bodyFont,20,CinematicUIArt.Ivory,TextAnchor.MiddleRight);
            equipmentIcon = CinematicUIArt.Rect(cluster,"Equipment symbol",bottom,new Vector2(-280,6),new Vector2(26,26)).gameObject.AddComponent<RawImage>();
            equipmentIcon.raycastTarget = false;
            var batteryTrack = CinematicUIArt.Image(CinematicUIArt.Rect(cluster,"Lamp charge track",bottom,new Vector2(0,0),new Vector2(183,2)),new Color(.55f,.63f,.66f,.35f));
            batteryFill = Meter(batteryTrack,CinematicUIArt.Ice);
            staminaTrack = CinematicUIArt.Image(CinematicUIArt.Rect(cluster,"Stamina and breath",bottom,new Vector2(0,68),new Vector2(220,4)),new Color(.55f,.63f,.66f,.28f));
            staminaFill = Meter(staminaTrack,CinematicUIArt.Ice);
            var hold = CinematicUIArt.Rect(cluster,"Breath hold indicator",bottom,new Vector2(-225,55),new Vector2(33,33));
            CinematicUIArt.Image(hold,new Color(.53f,.76f,.78f,.23f),CinematicUIArt.Ring);
            breathRing = CinematicUIArt.Image(CinematicUIArt.Rect(hold,"Breath reserve",Vector2.one*.5f,Vector2.zero,
                new Vector2(33,33)),CinematicUIArt.Ice,CinematicUIArt.Ring);
            breathRing.type = Image.Type.Filled;
            breathRing.fillMethod = Image.FillMethod.Radial360;
            breathRing.fillOrigin = (int)Image.Origin360.Top;
            hold.gameObject.SetActive(false);
            meterLabel = CinematicUIArt.Label(CinematicUIArt.Rect(cluster,"Stamina label",bottom,new Vector2(0,76),new Vector2(350,25)),theme.bodyFont,18,CinematicUIArt.Ice,TextAnchor.MiddleRight);
            pillText = CinematicUIArt.Label(CinematicUIArt.Rect(cluster,"Awareness status",bottom,new Vector2(0,113),new Vector2(280,24)),theme.headingFont,18,CinematicUIArt.Ivory,TextAnchor.MiddleRight);
            for (int i=0;i<dangerEdges.Length;i++)
            {
                var rect = CinematicUIArt.Rect(hud.transform,"Awareness falloff",Vector2.zero,Vector2.zero,new Vector2(160,0));
                rect.anchorMin = new Vector2(i,0); rect.anchorMax = new Vector2(i,1);
                rect.pivot = new Vector2(i,.5f);
                if (i == 1) rect.localScale = new Vector3(-1,1,1);
                if (i == 1) rect.pivot = new Vector2(0,.5f);
                rect.SetAsFirstSibling();
                dangerEdges[i] = CinematicUIArt.Image(rect,Color.clear,CinematicUIArt.Falloff);
            }
            foreach (var button in slotButtons) CinematicUIArt.Card(button,CinematicUIArt.Ice);
            if (inventoryPanel.transform.Find("InventoryWindow")?.GetComponent<Image>() is Image inventoryPaper)
                inventoryPaper.color = new Color(.053f,.080f,.108f,.96f);
            if (journalPanel.TryGetComponent(out Image journalPaper))
                journalPaper.color = new Color(.10f,.095f,.078f,.80f);
        }

        private static Image Meter(Image track, Color tint)
        {
            var rect = CinematicUIArt.Rect(track.transform,"Remaining",Vector2.zero,Vector2.zero,Vector2.zero);
            rect.anchorMax = Vector2.one;
            return CinematicUIArt.Image(rect,tint);
        }

        private void ClearSelection()
        {
            var current = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (current != null && current.transform.IsChildOf(transform)) eventSystem.SetSelectedGameObject(null);
        }
    }
}
