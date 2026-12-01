using BetterOtherRoles.Modules.Spectators;
using MiraAPI.Translation;

namespace BetterOtherRoles.Modules.Commands.Lobby;

/// <summary>
///     /spec: the local player becomes a spectator of the next games, or stops being one (TOU-Mira 1.7.9 /spec,
///     <see cref="BorSpectators"/>). Refused during the countdown, and while the host does not allow spectators.
/// </summary>
public sealed class SpecCommand : BorCommand
{
    public override string Name => "spec";

    public override CommandPlace Place => CommandPlace.Lobby;

    public override void Run(string args)
    {
        var local = PlayerControl.LocalPlayer;
        Info($"[Command] /spec: spectator now {BorSpectators.IsSpectator(local.PlayerId)}, allowed {BorSpectators.Allowed}, countdown {GameStartManager.InstanceExists && GameStartManager.Instance.startState == GameStartManager.StartingStates.Countdown}");
        if (args.Length > 0)
        {
            BorCommandUtils.Reply(MiraLocaleManager.Get("BetterOtherRoles.Command.NoArguments", "{0} takes no argument.").Replace("{0}", "/" + Name));
            return;
        }

        if (GameStartManager.InstanceExists && GameStartManager.Instance.startState == GameStartManager.StartingStates.Countdown)
        {
            BorCommandUtils.Reply(Get("Countdown", "You cannot change it while the game is starting."));
            return;
        }

        if (BorSpectators.IsSpectator(local.PlayerId))
        {
            BorSpectators.SetLocal(false);
            BorCommandUtils.Reply(Get("Off", "You are no longer a spectator."));
            return;
        }

        if (!BorSpectators.Allowed)
        {
            BorCommandUtils.Reply(Get("NotAllowed", "The host does not allow spectators."));
            return;
        }

        BorSpectators.SetLocal(true);
        BorCommandUtils.Reply(Get("On", "You are a spectator: you will watch the next games. /spec again to play."));
    }

    private static string Get(string key, string fallback) => MiraLocaleManager.Get("BetterOtherRoles.Command.Spec." + key, fallback);
}
