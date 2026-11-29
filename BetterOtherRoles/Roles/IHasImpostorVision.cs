namespace BetterOtherRoles.Roles;

/// <summary>
///     A role that can see as far as the impostors (<see cref="Patches.Roles.ImpostorVisionPatches"/>).
/// </summary>
public interface IHasImpostorVision
{
    /// <summary>
    ///     Gets a value indicating whether the role has the vision of the impostors now (an option of the role).
    /// </summary>
    bool HasImpostorVision { get; }
}
