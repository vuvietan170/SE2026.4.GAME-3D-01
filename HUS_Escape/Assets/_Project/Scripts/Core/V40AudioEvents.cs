using System;
using UnityEngine;

namespace HUSEscape.Core
{
    public static class V40AudioEvents
    {
        public static event Action<GameObject> LockedDoor;

        public static void ReportLocked(GameObject door) => LockedDoor?.Invoke(door);
    }
}
