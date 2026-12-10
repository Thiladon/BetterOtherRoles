using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using PowerTools;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Security Guard (BetterOtherRoles 1.7.1 SecurityGuard, <see cref="SecurityGuardRole"/>):
///     <list type="bullet">
///         <item>its screws seal the closest vent, or place a camera where it stands (not on MIRA HQ nor The Fungle);
///         the Security Guard sees them half transparent at once, everyone gets them after the next meeting (cameras
///         added to the security, sealed vents unusable);</item>
///         <item>once the screws are spent, it watches the cameras (the door log on MIRA HQ) from anywhere, with charges
///         (half of the most at the start, one more every few tasks).</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorSecurityGuard
{
    private const string SealedPrefix = "SealedVent_";
    private const string FuturePrefix = "FutureSealedVent_";

    private static readonly List<SurvCamera> FutureCameras = [];
    private static readonly List<Vent> FutureVents = [];

    private static int _placedCameras;

    // The local Security Guard.
    private static int _rechargeAt;

    private static SecurityGuardOptions Options => OptionGroupSingleton<SecurityGuardOptions>.Instance;

    /// <summary>
    ///     Gets the screws left of the local Security Guard.
    /// </summary>
    public static int Screws { get; private set; }

    /// <summary>
    ///     Gets the camera charges of the local Security Guard.
    /// </summary>
    public static int Charges { get; private set; }

    /// <summary>
    ///     Gets the camera or door log minigame opened by the local Security Guard.
    /// </summary>
    public static Minigame? Minigame { get; private set; }

    /// <summary>
    ///     Gets whether the map can get cameras (not MIRA HQ nor The Fungle).
    /// </summary>
    public static bool CanPlaceCameras => GameOptionsManager.Instance.currentNormalGameOptions.MapId is not (1 or 5);

    /// <summary>
    ///     Gets the vent the local Security Guard can seal: the closest one in reach, not sealed, not a box of the Trickster.
    /// </summary>
    /// <returns>The vent, or null.</returns>
    public static Vent? GetVentTarget()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !ShipStatus.Instance || ShipStatus.Instance.AllVents == null) return null;

        var position = local.GetTruePosition();
        Vent? target = null;
        var closest = float.MaxValue;
        foreach (var vent in ShipStatus.Instance.AllVents)
        {
            if (!vent || vent.name.StartsWith("JackInTheBoxVent_", StringComparison.Ordinal) || vent.name.StartsWith(SealedPrefix, StringComparison.Ordinal) ||
                vent.name.StartsWith(FuturePrefix, StringComparison.Ordinal)) continue;

            var distance = Vector2.Distance(vent.transform.position, position);
            if (distance > vent.UsableDistance || distance >= closest) continue;

            closest = distance;
            target = vent;
        }

        return target;
    }

    /// <summary>
    ///     Places a camera, seen by everyone after the next meeting.
    /// </summary>
    /// <param name="guard">The Security Guard.</param>
    /// <param name="position">Where.</param>
    [MethodRpc((uint)BorRpc.SecurityGuardPlaceCamera, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcPlaceCamera(PlayerControl guard, Vector2 position)
    {
        var reference = Object.FindObjectOfType<SurvCamera>();
        Info($"[SecurityGuard] Camera RPC at {position} (reference camera {(bool)reference})");
        if (!guard || !reference) return;

        if (guard.AmOwner) Screws -= (int)Options.CamPrice.Value;
        _placedCameras++;
        var camera = Object.Instantiate(reference);
        camera.transform.position = new Vector3(position.x, position.y, reference.transform.position.z - 1f);
        camera.CamName = $"Security Camera {_placedCameras}";
        camera.Offset = new Vector3(0f, 0f, camera.Offset.z);
        if (GameOptionsManager.Instance.currentNormalGameOptions.MapId is 2 or 4) camera.transform.localRotation = new Quaternion(0f, 0f, 1f, 1f);

        camera.gameObject.SetActive(guard.AmOwner);
        var renderer = camera.GetComponent<SpriteRenderer>();
        if (guard.AmOwner && renderer) renderer.color = new Color(1f, 1f, 1f, 0.5f);
        FutureCameras.Add(camera);
    }

    /// <summary>
    ///     Seals a vent, for everyone after the next meeting.
    /// </summary>
    /// <param name="guard">The Security Guard.</param>
    /// <param name="ventId">The vent.</param>
    [MethodRpc((uint)BorRpc.SecurityGuardSealVent, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSealVent(PlayerControl guard, int ventId)
    {
        var vent = ShipStatus.Instance ? ShipStatus.Instance.AllVents.FirstOrDefault(x => x && x.Id == ventId) : null;
        Info($"[SecurityGuard] Seal RPC for vent {ventId} (found {(bool)vent})");
        if (!guard || !vent) return;

        if (guard.AmOwner)
        {
            Screws -= (int)Options.VentPrice.Value;
            SetSealedLook(vent!, 0.5f);
            vent!.name = FuturePrefix + vent.name;
        }

        FutureVents.Add(vent!);
    }

    /// <summary>
    ///     Opens the cameras (the door log on MIRA HQ) from anywhere, for a charge.
    /// </summary>
    /// <returns>Whether they opened.</returns>
    public static bool OpenCameras()
    {
        var map = GameOptionsManager.Instance.currentNormalGameOptions.MapId;
        if (!Minigame)
        {
            var consoles = Object.FindObjectsOfType<SystemConsole>();
            var console = map switch
            {
                1 => consoles.FirstOrDefault(x => x.gameObject.name.Contains("SurvLogConsole")),
                0 or 3 => consoles.FirstOrDefault(x => x.gameObject.name.Contains("SurvConsole")),
                4 => consoles.FirstOrDefault(x => x.gameObject.name.Contains("task_cams")),
                _ => consoles.FirstOrDefault(x => x.gameObject.name.Contains("Surv_Panel") || x.name.Contains("Cam") || x.name.Contains("BinocularsSecurityConsole")),
            };
            Info($"[SecurityGuard] Cameras: console {(console ? console!.name : "none")} on map {map}");
            if (!console || !Camera.main) return false;

            Minigame = Object.Instantiate(console!.MinigamePrefab, Camera.main!.transform, false);
        }

        Minigame!.transform.SetParent(Camera.main!.transform, false);
        Minigame.transform.localPosition = new Vector3(0f, 0f, -50f);
        Minigame.Begin(null);
        Charges--;

        var local = PlayerControl.LocalPlayer;
        if (Options.CantMoveDuringCam.Value) local.moveable = false;
        local.NetTransform.Halt();
        return true;
    }

    /// <summary>
    ///     Closes the cameras at the end of their time.
    /// </summary>
    public static void CloseCameras()
    {
        if (Minigame && Minigame.Instance == Minigame) Minigame!.ForceClose();
        if (PlayerControl.LocalPlayer) PlayerControl.LocalPlayer.moveable = true;
    }

    // After a meeting: the cameras and the sealed vents for everyone (BOR ExileControllerPatch).
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro || !ShipStatus.Instance) return;

        if (FutureCameras.Count > 0)
        {
            var cameras = ShipStatus.Instance.AllCameras.ToList();
            foreach (var camera in FutureCameras.Where(x => x))
            {
                camera.gameObject.SetActive(true);
                var renderer = camera.GetComponent<SpriteRenderer>();
                if (renderer) renderer.color = Color.white;
                cameras.Add(camera);
            }

            ShipStatus.Instance.AllCameras = cameras.ToArray();
            Info($"[SecurityGuard] Meeting over: {FutureCameras.Count} camera(s) added, {cameras.Count} in all");
        }

        foreach (var vent in FutureVents.Where(x => x))
        {
            SetSealedLook(vent, 1f);
            vent.name = SealedPrefix + vent.name.Replace(FuturePrefix, string.Empty, StringComparison.Ordinal);
        }

        if (FutureVents.Count > 0) Info($"[SecurityGuard] Meeting over: {FutureVents.Count} vent(s) sealed");
        FutureCameras.Clear();
        FutureVents.Clear();
    }

    // A sealed vent cannot be used (BOR VentCanUsePatch).
    [HarmonyPatch(typeof(Vent), nameof(Vent.CanUse))]
    [HarmonyPostfix]
    public static void VentCanUsePostfix(Vent __instance, ref float __result, ref bool canUse, ref bool couldUse)
    {
        if (!__instance.name.StartsWith(SealedPrefix, StringComparison.Ordinal)) return;

        canUse = couldUse = false;
        __result = float.MaxValue;
    }

    // A camera charge more every few tasks done, up to the most.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead || local.Data.Role is not SecurityGuardRole || local.Data.Tasks == null) return;

        var done = local.Data.Tasks.ToArray().Count(x => x.Complete);
        while (done >= _rechargeAt)
        {
            _rechargeAt += Mathf.Max(1, (int)Options.CamRechargeTasks.Value);
            if (Charges < (int)Options.CamMaxCharges.Value) Charges++;
            Info($"[SecurityGuard] {done} tasks done: {Charges} charge(s), next at {_rechargeAt}");
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        FutureCameras.Clear();
        FutureVents.Clear();
        _placedCameras = 0;
        Minigame = null;
        Screws = (int)Options.TotalScrews.Value;
        Charges = (int)Options.CamMaxCharges.Value / 2;
        _rechargeAt = Mathf.Max(1, (int)Options.CamRechargeTasks.Value);
    }

    /// <summary>
    ///     State of the local Security Guard given to the new one by a shift (<see cref="Modifiers.BorShiftState"/>):
    ///     screws, charges, tasks left before the next charge.
    /// </summary>
    /// <param name="local">The local player.</param>
    /// <returns>The state.</returns>
    public static int[] SaveShiftState(PlayerControl local) =>
        [Screws, Charges, _rechargeAt - Modifiers.BorShiftState.TasksDone(local)];

    /// <summary>
    ///     Takes the state of the former Security Guard after a shift; the next charge counts on the tasks of the new one.
    /// </summary>
    /// <param name="local">The local player.</param>
    /// <param name="values">The state from <see cref="SaveShiftState"/>.</param>
    public static void LoadShiftState(PlayerControl local, int[] values)
    {
        Screws = values[0];
        Charges = values[1];
        _rechargeAt = Modifiers.BorShiftState.TasksDone(local) + Mathf.Max(1, values[2]);
        Info($"[SecurityGuard] State after the shift: {Screws} screws, {Charges} charge(s), next at {_rechargeAt}"); // Development Debug Log
    }

    // The sealed vent of BOR: planks on the vent, still or animated, or the one of The Fungle.
    private static void SetSealedLook(Vent vent, float alpha)
    {
        var animator = vent.GetComponent<SpriteAnim>();
        var renderer = vent.myRend;
        var sprite = animator ? BorAssets.AnimatedVentSealed : BorAssets.StaticVentSealed;
        if (GameOptionsManager.Instance.currentNormalGameOptions.MapId == 5 && vent.transform.childCount > 3)
        {
            var child = vent.transform.GetChild(3);
            sprite = BorAssets.FungleVentSealed;
            renderer = child.GetComponent<SpriteRenderer>();
            animator = child.GetComponent<SpriteAnim>();
        }

        vent.EnterVentAnim = vent.ExitVentAnim = null;
        if (animator) animator!.Stop();
        if (!renderer) return;

        renderer!.sprite = sprite.LoadAsset();
        BorSpriteUtils.KeepLoaded(renderer.sprite);
        renderer.color = new Color(1f, 1f, 1f, alpha);
    }
}
