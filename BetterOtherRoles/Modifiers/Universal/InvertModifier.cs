using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Invert (BetterOtherRoles 1.7.1): the movements of the local player are inverted, until
///     <see cref="InvertOptions.Meetings"/> meetings have passed (one count for the whole game, as in BetterOtherRoles,
///     shown in the description).
/// </summary>
[HarmonyPatch]
public sealed class InvertModifier : BorGameModifier
{
    // Meetings left with inverted controls.
    private static int _meetingsLeft;

    public override string IdPart => "Invert";

    public override IBorModifierOptions Options => OptionGroupSingleton<InvertOptions>.Instance;

    public override string GetDescription() => $"{base.GetDescription()} ({_meetingsLeft})";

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
