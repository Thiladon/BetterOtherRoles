namespace BetterOtherRoles.Utilities;

/// <summary>
///     The map of the game, read safely.
/// </summary>
public static class BorMapUtils
{
    /// <summary>
    ///     Gets the id of the map set in the options, 0 (The Skeld) while there are none yet: on a client, the buttons are
    ///     made (HudManager.Start) before the options of the host arrive, and a button that fails then is never made.
    /// </summary>
    public static byte CurrentMapId
    {
        get
        {
            var manager = GameOptionsManager.Instance;
            if (manager == null || manager.currentNormalGameOptions == null) return 0;

            return manager.currentNormalGameOptions.MapId;
        }
    }
}
