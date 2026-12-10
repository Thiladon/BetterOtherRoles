using BetterOtherRoles.Modules.Roles;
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
///     Chameleon (BetterOtherRoles 1.7.1): once it has stood still for <see cref="ChameleonOptions.HoldDuration"/>
///     seconds, it fades in <see cref="ChameleonOptions.FadeDuration"/> seconds down to
///     <see cref="ChameleonOptions.MinVisibility"/> (body, cosmetics, pet, name and outline). Ghosts always see it at
///     least at 10 %. An invisible Ninja is left alone. Every client works it out from the animations, every frame.
/// </summary>
[HarmonyPatch]
public sealed class ChameleonModifier : BorGameModifier
{
    // Player id → last time it moved.
    private static readonly Dictionary<byte, float> LastMoved = [];

    public override string IdPart => "Chameleon";

    public override IBorModifierOptions Options => OptionGroupSingleton<ChameleonOptions>.Instance;

    // After each meeting, everyone is fully visible again (BetterOtherRoles ExileControllerPatch).
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event) => LastMoved.Clear();

    /// <summary>
    ///     Gets how visible a player is for the local player (1 for a player who is not a Chameleon).
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The visibility, from 0 to 1.</returns>
    public static float Visibility(byte playerId)
    {
        var visibility = 1f;
        if (LastMoved.TryGetValue(playerId, out var lastMoved))
        {
            var options = OptionGroupSingleton<ChameleonOptions>.Instance;
            var minVisibility = options.MinVisibility.Value / 100f;
            var still = Time.time - lastMoved - options.HoldDuration.Value;
            if (still > options.FadeDuration.Value)
                visibility = minVisibility;
            else if (still > 0f)
                visibility = (1f - still / options.FadeDuration.Value) * (1f - minVisibility) + minVisibility;
        }

        // Ghosts can always see it.
        var local = PlayerControl.LocalPlayer;
        if (local && local.Data != null && local.Data.IsDead && visibility < 0.1f) visibility = 0.1f;

        return visibility;
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (!ShipStatus.Instance || !AmongUsClient.Instance || !AmongUsClient.Instance.IsGameStarted) return;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null || !player.HasModifier<ChameleonModifier>() || BorNinja.IsInvisible(player.PlayerId)) continue;

            var physics = player.MyPhysics;
            if (physics && physics.Animations.Animator.GetCurrentAnimation() != physics.Animations.group.IdleAnim)
                LastMoved[player.PlayerId] = Time.time;

            var visibility = Visibility(player.PlayerId);
            LogState(player, visibility); // Development Debug Log
            var petVisibility = visibility;
            if (player.Data.IsDead)
            {
                visibility = 0.5f;
                petVisibility = 1f;
            }

            SetAlpha(player, visibility, petVisibility);
        }
    }

    // Development Debug Log: player id → last state logged (visible, fading, faded).
    private static readonly Dictionary<byte, string> LoggedStates = [];

    // Development Debug Log: logs when a Chameleon becomes visible, starts fading or is fully faded.
    private static void LogState(PlayerControl player, float visibility)
    {
        var minVisibility = OptionGroupSingleton<ChameleonOptions>.Instance.MinVisibility.Value / 100f;
        var state = "fading";
        
        if (visibility >= 1f)
            state = "visible";
        else if (visibility <= Mathf.Max(minVisibility, 0.1f) + 0.001f)
            state = "faded";
        if (LoggedStates.TryGetValue(player.PlayerId, out var last) && last == state) return;

        LoggedStates[player.PlayerId] = state;
        Info($"[Chameleon] {player.Data.PlayerName}: {state} (visibility {visibility:0.00}, dead {player.Data.IsDead})");
    }

    private static void SetAlpha(PlayerControl player, float visibility, float petVisibility)
    {
        var cosmetics = player.cosmetics;
        if (!cosmetics || cosmetics.currentBodySprite == null || !cosmetics.currentBodySprite.BodySprite) return;

        // Sometimes parts are missing (as BetterOtherRoles notes): the errors are ignored.
        try
        {
            cosmetics.SetPhantomRoleAlpha(visibility);

            // The outline of a target (kill button...) fades too (BetterOtherRoles setPlayerOutline). Not with a patch
            // on CosmeticsLayer.SetOutline: patching it loses the color passed (Il2Cpp Nullable<Color>), outlines turn white.
            var material = cosmetics.currentBodySprite.BodySprite.material;
            if (material && material.GetFloat("_Outline") > 0f)
                material.SetColor("_OutlineColor", material.GetColor("_OutlineColor").SetAlpha(visibility));
            if (cosmetics.skin && cosmetics.skin.layer) cosmetics.skin.layer.color = cosmetics.skin.layer.color.SetAlpha(visibility);
            if (cosmetics.currentPet) cosmetics.currentPet.SetAlpha(petVisibility);
            if (AmongUs.Data.DataManager.Settings.Accessibility.ColorBlindMode && cosmetics.colorBlindText)
                cosmetics.colorBlindText.color = cosmetics.colorBlindText.color.SetAlpha(visibility);
            if (cosmetics.nameText) cosmetics.nameText.color = cosmetics.nameText.color.SetAlpha(visibility);
        }
        catch (Exception exception)
        {
            Info($"[Chameleon] Alpha not set on {player.Data.PlayerName}: {exception.Message}");
        }
    }
}
