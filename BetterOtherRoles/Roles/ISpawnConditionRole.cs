namespace BetterOtherRoles.Roles;

/// <summary>
///     A role that is only drawn when the game allows it (the Spy only with more than one impostor, BetterOtherRoles 1.7.1
///     RoleAssignmentPatch). Applied by both draws (<see cref="Modules.Roles.BorRoleSelector"/>,
///     <see cref="Modules.Roles.BorRoleListSelector"/>).
/// </summary>
public interface ISpawnConditionRole
{
    /// <summary>
    ///     Gets whether the role can be drawn in this game.
    /// </summary>
    /// <param name="impostorCount">The number of impostors of the game.</param>
    /// <returns>Whether it can.</returns>
    bool CanSpawn(int impostorCount);
}
