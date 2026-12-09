using BetterOtherRoles.Modules.Modifiers;
using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using BetterOtherRoles.Utilities;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     VIP (BetterOtherRoles 1.7.1): when it is murdered, everyone sees a flash, in the color of its team with
///     <see cref="VipOptions.ShowTeamColor"/> (white for a crewmate, red for an impostor, blue for a neutral), else
///     yellow. Hidden from its own player until death with <see cref="ModifierOptions.HiddenUntilDeath"/>.
/// </summary>
public sealed class VipModifier : BorGameModifier
{
    public override string IdPart => "Vip";

    public override IBorModifierOptions Options => OptionGroupSingleton<VipOptions>.Instance;

    public override bool HideOnUi => ModifierOptions.IsHidden(Player) || base.HideOnUi;

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        var target = @event.Target;
        if (!target || !target.HasModifier<VipModifier>()) return;

        var color = Color.yellow;
        if (OptionGroupSingleton<VipOptions>.Instance.ShowTeamColor.Value)
        {
            var role = Patches.Roles.AliveRolePatches.GetRole(target);
            color = Color.white;
            if (role && role!.IsImpostor)
                color = Color.red;
            else if (BorModifierSelector.IsNeutral(role))
                color = Color.blue;
        }

        Info($"[Vip] {target.Data.PlayerName} murdered: flash #{ColorUtility.ToHtmlStringRGB(color)}"); // Development Debug Log
        BorFlash.Show(color, 1.5f);
    }
}
