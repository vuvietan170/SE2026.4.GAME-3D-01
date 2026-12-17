namespace HUSEscape.Core
{
    /// <summary>Stable semantic identifiers for game audio.</summary>
    public enum AudioCueId
    {
        Footstep_Walk = 0,
        Footstep_Run = 1,
        Jump = 2,
        Land = 3,
        Door_Open = 4,
        Door_Locked = 5,
        Item_Pickup = 6,
        Puzzle_Solved = 7,
        UI_Click = 8,
        Dog_Bark = 9,
        Guard_Alert = 10,
        BGM_Menu = 11,
        BGM_Gameplay = 12,
        Ambience_Lab = 13,
        Ambience_Campus = 14,
        Door_Close = 15
    }

    public enum AudioCueChannel { Sfx = 0, Music = 1, Ambience = 2 }
}

