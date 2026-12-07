using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Utilities;

/// <summary>
///     Helpers for the meeting screen.
/// </summary>
public static class BorMeetingUtils
{
    /// <summary>
    ///     Finds the "PhoneUI" object of the meeting (the parent of the extra buttons, as BetterOtherRoles 1.7.1): among
    ///     the objects of the meeting first, else in the whole scene, as BetterOtherRoles 1.7.1 does.
    /// </summary>
    /// <param name="meeting">The meeting.</param>
    /// <returns>The object, or null.</returns>
    public static Transform? FindPhone(MeetingHud meeting)
    {
        return meeting.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "PhoneUI") ??
               Object.FindObjectsOfType<Transform>().FirstOrDefault(x => x.name == "PhoneUI");
    }
}
