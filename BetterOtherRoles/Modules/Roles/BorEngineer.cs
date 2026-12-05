using System.Collections;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using HarmonyLib;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using Reactor.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Engineer (BetterOtherRoles 1.7.1 Engineer, <see cref="BorEngineerRole"/>): fixes the sabotages of its tasks from
///     anywhere (<see cref="Fix"/>; the lights through an RPC, the others through the systems of the game), with a flash
///     for the dead who see the other info; while it is in a vent, the impostors see the vents outlined (option).
/// </summary>
[HarmonyPatch]
public static class BorEngineer
{
    private const float FlashTime = 0.5f;

    private static readonly int OutlineId = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int AddColorId = Shader.PropertyToID("_AddColor");

    // Whether the vents are outlined for the local impostor, to take the outline off once.
    private static bool _outlined;

    /// <summary>
    ///     Fixes the sabotages of the local player's tasks (BetterOtherRoles 1.7.1 engineerRepairButton).
    /// </summary>
    public static void Fix()
    {
        var local = PlayerControl.LocalPlayer;
        var ship = ShipStatus.Instance;
        if (!local || !ship) return;

        RpcUsedRepair(local);
        foreach (var task in local.myTasks.ToArray())
        {
            if (!task) continue;

            Info($"[Engineer] Fixing {task.TaskType}");
            switch (task.TaskType)
            {
                case TaskTypes.FixLights:
                    RpcFixLights(local);
                    break;
                case TaskTypes.RestoreOxy:
                    ship.RpcUpdateSystem(SystemTypes.LifeSupp, 0 | 64);
                    ship.RpcUpdateSystem(SystemTypes.LifeSupp, 1 | 64);
                    break;
                case TaskTypes.ResetReactor:
                    ship.RpcUpdateSystem(SystemTypes.Reactor, 16);
                    break;
                case TaskTypes.ResetSeismic:
                    ship.RpcUpdateSystem(SystemTypes.Laboratory, 16);
                    break;
                case TaskTypes.FixComms:
                    ship.RpcUpdateSystem(SystemTypes.Comms, 16 | 0);
                    ship.RpcUpdateSystem(SystemTypes.Comms, 16 | 1);
                    break;
                case TaskTypes.StopCharles:
                    ship.RpcUpdateSystem(SystemTypes.Reactor, 0 | 16);
                    ship.RpcUpdateSystem(SystemTypes.Reactor, 1 | 16);
                    break;
            }
        }
    }

    /// <summary>
    ///     Sends to everyone that the lights are fixed: every switch as expected (BetterOtherRoles 1.7.1 engineerFixLights).
    /// </summary>
    /// <param name="engineer">The Engineer.</param>
    [MethodRpc((uint)BorRpc.EngineerFixLights, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcFixLights(PlayerControl engineer)
    {
        Info($"[Engineer] Fix lights RPC received from {(engineer && engineer.Data != null ? engineer.Data.PlayerName : "?")}");
        if (!ShipStatus.Instance || !ShipStatus.Instance.Systems.TryGetValue(SystemTypes.Electrical, out var system)) return;

        var switches = system.TryCast<SwitchSystem>();
        if (switches != null)
            switches.ActualSwitches = switches.ExpectedSwitches;
    }

    /// <summary>
    ///     Sends to everyone that the Engineer fixed a sabotage: a flash for the dead who see the other info.
    /// </summary>
    /// <param name="engineer">The Engineer.</param>
    [MethodRpc((uint)BorRpc.EngineerUsedRepair, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcUsedRepair(PlayerControl engineer)
    {
        Info($"[Engineer] Repair RPC received from {(engineer && engineer.Data != null ? engineer.Data.PlayerName : "?")}, ghost info {BorGhostInfo.SeesTasks}");
        if (BorGhostInfo.SeesTasks)
            Coroutines.Start(CoFlash());
    }

    private static IEnumerator CoFlash()
    {
        var screen = HudManager.Instance ? HudManager.Instance.FullScreen : null;
        if (!screen) yield break;

        var wasActive = screen!.gameObject.activeSelf;
        screen.gameObject.SetActive(true);
        var color = BorColors.Engineer;
        for (var time = 0f; time < FlashTime; time += Time.deltaTime)
        {
            if (!screen) yield break;

            color.a = Mathf.Clamp01(Mathf.Sin(time / FlashTime * Mathf.PI)) * 0.75f;
            screen.color = color;
            yield return null;
        }

        if (!screen) yield break;

        screen.color = Color.clear;
        screen.gameObject.SetActive(wasActive);
    }

    // The vents outlined in the color of the Engineer for the impostors while it is in one (BOR engineerUpdate).
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        var ship = ShipStatus.Instance;
        if (!local || local.Data == null || !local.Data.Role || !local.Data.Role.IsImpostor || !ship ||
            !OptionGroupSingleton<EngineerOptions>.Instance.HighlightForImpostors.Value)
            return;

        var engineerInVent = PlayerControl.AllPlayerControls.ToArray().Any(x => x && x.inVent && x.Data != null && x.Data.Role is BorEngineerRole);
        if (!engineerInVent && !_outlined) return;

        if (engineerInVent != _outlined)
            Info($"[Engineer] Vents {(engineerInVent ? "outlined: an Engineer is in a vent" : "no longer outlined")}");
        _outlined = engineerInVent;
        foreach (var vent in ship.AllVents)
        {
            if (!vent || !vent.myRend || !vent.myRend.material) continue;

            var material = vent.myRend.material;
            if (engineerInVent)
            {
                material.SetFloat(OutlineId, 1f);
                material.SetColor(OutlineColorId, BorColors.Engineer);
            }
            else if (material.GetColor(AddColorId) != Color.red)
            {
                // Not the vent the impostor is next to (the game outlines it).
                material.SetFloat(OutlineId, 0f);
            }
        }
    }
}
