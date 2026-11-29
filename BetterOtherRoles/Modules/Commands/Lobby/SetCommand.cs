using BetterOtherRoles.Modules.Roles;

namespace BetterOtherRoles.Modules.Commands.Lobby;

/// <summary>
///     /set {player} {role | faction | none}: guarantees a role (English name in one word: Sheriff, SecurityGuard) or a
///     faction (Impostor, Crewmate, Neutral) to a player for the next game only; none takes it back; /set alone lists
///     them. Admins only, host or not; the answer is for the admin only (<see cref="BorRoleGuarantees"/>).
/// </summary>
public sealed class SetCommand : BorCommand
{
    public override string Name => "set";

    public override CommandAccess Access => CommandAccess.Admin;

    public override CommandPlace Place => CommandPlace.Lobby;

    public override void Run(string args) => BorRoleGuarantees.Request(args);
}
