using BetterOtherRoles.Assets;
using BetterOtherRoles.Buttons.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     The buttons of MiraAPI are copies of the ability button of the game, which shows a "comms down" icon on every one
///     of them for a crewmate while the comms are sabotaged. It is hidden on the buttons of the mod, except the Repair
///     button of the Engineer: there, it shows the icon of the sabotage it would fix (icons of the mod in the style of the
///     comms one; the comms one for the comms).
/// </summary>
[HarmonyPatch]
public static class AbilityButtonSabotagePatches
{
    // The icon of each sabotage the Engineer fixes; null: the comms icon of the game. The seismic stabilizers (Polus)
    // and the crash course (Airship) are the reactor of their map.
    private static readonly Dictionary<TaskTypes, LoadableAsset<Sprite>?> SabotageIcons = new()
    {
        [TaskTypes.FixLights] = BorAssets.SabotageLightsIcon,
        [TaskTypes.RestoreOxy] = BorAssets.SabotageOxygenIcon,
        [TaskTypes.ResetReactor] = BorAssets.SabotageReactorIcon,
        [TaskTypes.ResetSeismic] = BorAssets.SabotageReactorIcon,
        [TaskTypes.StopCharles] = BorAssets.SabotageReactorIcon,
        [TaskTypes.FixComms] = null,
    };

    // The sprites loaded, kept loaded (the game unloads the unused assets after a game).
    private static readonly Dictionary<TaskTypes, Sprite> Sprites = [];

    // The comms icon of the game, given back to the Repair button during a comms sabotage.
    private static Sprite? _commsIcon;
    private static string _lastIcon = string.Empty;

    // How far the icon goes down on the Repair button, and its place on the button of the game.
    private const float IconDrop = -0.1f;
    private static Vector3? _iconPosition;

    [HarmonyPatch(typeof(AbilityButton), "Update")]
    [HarmonyPostfix]
    public static void UpdatePostfix(AbilityButton __instance)
    {
        var hud = HudManager.Instance;
        var commsDown = __instance.commsDown;
        if (!hud || __instance == hud.AbilityButton || !commsDown) return;

        var repair = CustomButtonSingleton<EngineerRepairButton>.Instance;
        if (repair == null || !repair.Button || repair.Button!.Pointer != __instance.Pointer)
        {
            if (commsDown.activeSelf) commsDown.SetActive(false);
            return;
        }

        var renderer = commsDown.GetComponent<SpriteRenderer>();
        if (!renderer) return;

        if (!_commsIcon) _commsIcon = renderer.sprite;
        var sabotage = CurrentSabotage();
        var icon = sabotage.HasValue ? Icon(sabotage.Value) : null;

        var name = sabotage?.ToString() ?? string.Empty;
        if (name != _lastIcon)
            Info($"[SabotageIcon] Repair button icon: {(sabotage.HasValue ? name : "none")} ({(icon ? icon!.name : "no sprite")})"); // Development Debug Log
        _lastIcon = name;

        if (!icon)
        {
            if (commsDown.activeSelf) commsDown.SetActive(false);
            return;
        }

        if (renderer.sprite != icon) renderer.sprite = icon;
        if (!commsDown.activeSelf) commsDown.SetActive(true);

        // A little lower than on the buttons of the game: it covered the top of the button.
        var transform = commsDown.transform;
        _iconPosition ??= transform.localPosition;
        var position = _iconPosition.Value + new Vector3(0f, IconDrop, 0f);
        if (transform.localPosition != position)
        {
            Info($"[SabotageIcon] Icon moved from {transform.localPosition} to {position}"); // Development Debug Log
            transform.localPosition = position;
        }
    }

    // The sabotage the local player would fix (the first sabotage task), or null.
    private static TaskTypes? CurrentSabotage()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local) return null;

        foreach (var task in local.myTasks.ToArray())
        {
            if (task && SabotageIcons.ContainsKey(task.TaskType)) return task.TaskType;
        }

        return null;
    }

    // The icon of a sabotage: the comms one of the game, or one of the mod (loaded once, reloaded if destroyed).
    private static Sprite? Icon(TaskTypes sabotage)
    {
        var asset = SabotageIcons[sabotage];
        if (asset == null) return _commsIcon;

        if (Sprites.TryGetValue(sabotage, out var sprite) && sprite) return sprite;

        sprite = asset.LoadAsset();
        if (!sprite) return _commsIcon;

        BorSpriteUtils.KeepLoaded(sprite);
        Sprites[sabotage] = sprite;
        return sprite;
    }
}
