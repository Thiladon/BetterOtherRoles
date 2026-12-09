using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Invert (BetterOtherRoles 1.7.1): the movements of the local player are inverted, until
///     <see cref="InvertOptions.Meetings"/> meetings have passed (one count for the whole game, as in BetterOtherRoles;
///     the meetings left shown in the description during a game).
/// </summary>
[HarmonyPatch]
public sealed class InvertModifier : BorGameModifier
{
    // Meetings left with inverted controls.
    private static int _meetingsLeft;

    public override string IdPart => "Invert";

    public override IBorModifierOptions Options => OptionGroupSingleton<InvertOptions>.Instance;

    // Out of a game (options, wiki): the description alone; in a game, the meetings left, or the end of the effect.
    public override string GetDescription()
    {
        if (!AmongUsClient.Instance || !AmongUsClient.Instance.IsGameStarted) return base.GetDescription();
        if (_meetingsLeft <= 0) return MiraLocaleManager.Get("BetterOtherRoles.Modifier.Invert.Over", "Your movements are back to normal.");

        return MiraLocaleManager.Get("BetterOtherRoles.Modifier.Invert.MeetingsLeft", "Your movements are inverted ({0} meetings left).")
            .Replace("{0}", _meetingsLeft.ToString(BetterOtherRolesPlugin.Culture));
    }

    // Set at the game start already: the intro shows the description before the first round starts.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix() => _meetingsLeft = Mathf.RoundToInt(OptionGroupSingleton<InvertOptions>.Instance.Meetings.Value);

    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            _meetingsLeft = Mathf.RoundToInt(OptionGroupSingleton<InvertOptions>.Instance.Meetings.Value);
            return;
        }

        if (_meetingsLeft > 0) _meetingsLeft--;
        Info($"[Invert] Meetings left: {_meetingsLeft}");
    }

    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.FixedUpdate))]
    [HarmonyPostfix]
    public static void FixedUpdatePostfix(PlayerPhysics __instance)
    {
        if (_meetingsLeft <= 0 || !__instance.AmOwner || !AmongUsClient.Instance || AmongUsClient.Instance.GameState != InnerNet.InnerNetClient.GameStates.Started) return;

        var player = __instance.myPlayer;
        if (!player || player.Data == null || player.Data.IsDead || !player.CanMove || !player.HasModifier<InvertModifier>()) return;

        __instance.body.velocity *= -1f;
    }
}
