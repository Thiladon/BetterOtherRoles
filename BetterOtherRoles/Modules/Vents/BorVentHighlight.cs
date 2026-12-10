using BetterOtherRoles.Options;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Roles.Neutral;
using HarmonyLib;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Modules.Vents;

/// <summary>
///     The vents outlined for the impostors while a non-impostor role that vents is in one, in the color of that role
///     (BetterOtherRoles 1.7.1 engineerUpdate, for the Engineer only; the Jester, the Vulture and the Thief have the
///     option too): every vent, or only the network of its vent (<see cref="GameplayOptions.VentHighlightNetworkOnly"/>).
/// </summary>
[HarmonyPatch]
public static class BorVentHighlight
{
    private static readonly int OutlineId = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int AddColorId = Shader.PropertyToID("_AddColor");

    // Whether the vents are outlined for the local impostor, to take the outline off once.
    private static bool _outlined;

    // The ids of the vents outlined, for the log when they change.
    private static string _outlinedKey = string.Empty;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        var ship = ShipStatus.Instance;
        if (!local || local.Data == null || !local.Data.Role || !local.Data.Role.IsImpostor || !ship) return;

        var venters = PlayerControl.AllPlayerControls.ToArray()
            .Where(x => x && x.inVent && x.Data != null && HighlightColor(x.Data.Role).HasValue).ToList();
        var inVent = venters.Count > 0;
        if (!inVent && !_outlined) return;

        var outlined = inVent ? OutlinedVents(ship, venters) : [];
        var key = string.Join(",", outlined.Keys.OrderBy(x => x));
        if (inVent != _outlined || key != _outlinedKey) // Development Debug Log
        {
            var color = outlined.Count > 0 ? outlined.Values.First().ToString() : "-";
            Info($"[VentHighlight] {(inVent ? $"[{string.Join(", ", venters.Select(x => $"{x.Data.PlayerName} ({x.Data.Role.GetType().Name})"))}] in a vent: vents [{key}] outlined, color {OptionGroupSingleton<GameplayOptions>.Instance.VentHighlightColor.Value} {color}" : "no longer outlined")}");
        }
        _outlined = inVent;
        _outlinedKey = key;
        foreach (var vent in ship.AllVents)
        {
            if (!vent || !vent.myRend || !vent.myRend.material) continue;

            var material = vent.myRend.material;
            if (outlined.TryGetValue(vent.Id, out var color))
            {
                material.SetFloat(OutlineId, 1f);
                material.SetColor(OutlineColorId, color);
            }
            else if (material.GetColor(AddColorId) != Color.red)
            {
                // Not the vent the impostor is next to (the game outlines it).
                material.SetFloat(OutlineId, 0f);
            }
        }
    }

    // The vents to outline (id, color): every vent, or only the network of the vent of each player
    // (GameplayOptions.VentHighlightNetworkOnly), in the color of the role of the first player in it.
    private static Dictionary<int, Color> OutlinedVents(ShipStatus ship, List<PlayerControl> venters)
    {
        var vents = ship.AllVents.Where(x => x).ToList();
        var outlined = new Dictionary<int, Color>();
        if (!OptionGroupSingleton<GameplayOptions>.Instance.VentHighlightNetworkOnly.Value)
        {
            var color = HighlightColor(venters[0].Data.Role)!.Value;
            foreach (var vent in vents) outlined[vent.Id] = color;
            return outlined;
        }

        foreach (var player in venters)
        {
            // The vent the player is in: the closest one (a player in a vent stands on it).
            var position = (Vector2)player.transform.position;
            var start = vents.OrderBy(x => Vector2.Distance(position, x.transform.position)).FirstOrDefault();
            if (!start) continue;

            var color = HighlightColor(player.Data.Role)!.Value;
            var queue = new Queue<Vent>();
            queue.Enqueue(start!);
            while (queue.Count > 0)
            {
                var vent = queue.Dequeue();
                if (!outlined.TryAdd(vent.Id, color)) continue;

                foreach (var next in new[] { vent.Left, vent.Center, vent.Right })
                {
                    if (next && !outlined.ContainsKey(next.Id)) queue.Enqueue(next);
                }
            }
        }

        return outlined;
    }

    // The outline color of a role whose option shows the impostors the vents while it is in one; null otherwise. The
    // color of the role, of its faction or the common one (GameplayOptions.VentHighlightColor).
    private static Color? HighlightColor(RoleBehaviour? role)
    {
        Color? roleColor = role switch
        {
            BorEngineerRole when OptionGroupSingleton<EngineerOptions>.Instance.HighlightForImpostors.Value => BorColors.Engineer,
            JesterRole when OptionGroupSingleton<JesterOptions>.Instance.HighlightForImpostors.Value => BorColors.Jester,
            VultureRole when OptionGroupSingleton<VultureOptions>.Instance.HighlightForImpostors.Value => BorColors.Vulture,
            ThiefRole when OptionGroupSingleton<ThiefOptions>.Instance.HighlightForImpostors.Value => BorColors.Thief,
            _ => null,
        };
        if (!roleColor.HasValue) return null;

        return OptionGroupSingleton<GameplayOptions>.Instance.VentHighlightColor.Value switch
        {
            VentHighlightColor.Faction => Roles.BorRoleSelector.GetFaction(role!) == Roles.BorFaction.Neutral ? BorColors.Neutral : BorColors.Crewmate,
            VentHighlightColor.Common => BorColors.Engineer,
            _ => roleColor,
        };
    }
}
