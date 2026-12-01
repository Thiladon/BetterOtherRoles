using BetterOtherRoles.Roles.Other;
using HarmonyLib;
using MiraAPI.Translation;
using TMPro;
using UnityEngine;

namespace BetterOtherRoles.Modules.Spectators;

/// <summary>
///     "(Spectator)" above the name of a spectator in the lobby (<see cref="BorSpectators"/>), in the color of the role,
///     at 75 % of the name, written in the name text itself as the role in game
///     (<see cref="Patches.Misc.RoleNamePatches"/>). The name never moves; it is given back when the player stops being
///     one.
/// </summary>
[HarmonyPatch]
public static class BorSpectatorLobbyName
{
    private const string Size = "75%";

    // Players whose name text has the line, with the alignment of the name before it: given back when they stop being
    // spectators.
    private static readonly Dictionary<byte, TextAlignmentOptions> Marked = [];

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (!LobbyBehaviour.Instance || !AmongUsClient.Instance || AmongUsClient.Instance.IsGameStarted)
        {
            Marked.Clear();
            return;
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || !player.Data || !player.cosmetics || !player.cosmetics.nameText) continue;

            var name = player.cosmetics.nameText;
            if (!BorSpectators.IsSpectator(player.Data))
            {
                if (!Marked.Remove(player.PlayerId, out var alignment)) continue;

                Info($"[SpectatorName] {player.Data.PlayerName} no longer a spectator: lobby name given back");
                name.text = player.Data.PlayerName;
                name.alignment = alignment;
                continue;
            }

            Marked.TryAdd(player.PlayerId, name.alignment);

            // Hidden in the last game (BorSpectatorCamera): seen again in the lobby.
            if (!player.Visible)
                Info($"[SpectatorName] {player.Data.PlayerName} visible again in the lobby");
            if (!player.Visible) player.Visible = true;
            var text = $"{Line}\n{player.Data.PlayerName}";
            if (name.text == text) continue;

            Info($"[SpectatorName] {player.Data.PlayerName} marked as spectator in the lobby (name was \"{name.text}\")");

            // Grows up from the bottom of the name, which stays in place.
            name.text = text;
            name.alignment = TextAlignmentOptions.Bottom;
        }
    }

    private static string Line
    {
        get
        {
            var role = MiraLocaleManager.Get("BetterOtherRoles.Role.Spectator", "Spectator");
            return $"<size={Size}><color=#{ColorUtility.ToHtmlStringRGBA(SpectatorRole.Color)}>({role})</color></size>";
        }
    }
}
