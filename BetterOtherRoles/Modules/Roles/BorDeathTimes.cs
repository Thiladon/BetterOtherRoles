using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Killer and time of each murder of the game, on every client (BetterOtherRoles 1.7.1 GameHistory.deadPlayers),
///     for the body reports of the Detective and the Medic.
/// </summary>
[HarmonyPatch]
public static class BorDeathTimes
{
    private static readonly Dictionary<byte, Death> Deaths = [];

    /// <summary>
    ///     Gets the murder of a player, or null when it was not murdered.
    /// </summary>
    /// <param name="victimId">The id of the dead player.</param>
    /// <returns>The killer and the seconds since the murder, or null.</returns>
    public static (PlayerControl Killer, float Seconds)? Get(byte victimId)
    {
        if (!Deaths.TryGetValue(victimId, out var death) || !death.Killer) return null;

        return (death.Killer, (float)(DateTime.UtcNow - death.Time).TotalSeconds);
    }

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (!@event.Target || !@event.Source) return;

        Deaths[@event.Target.PlayerId] = new Death(@event.Source, DateTime.UtcNow);
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Deaths.Clear();
    }

    private sealed record Death(PlayerControl Killer, DateTime Time);
}
