namespace BetterOtherRoles.Roles;

/// <summary>
///     A role that uses the vents as set in its options (Jester, Vulture), with its own vent button
///     (<see cref="Buttons.BorVentButton"/>).
/// </summary>
public interface IBorVentRole
{
    /// <summary>
    ///     Gets what the role can do with the vents.
    /// </summary>
    BorVentMode VentMode { get; }
}

/// <summary>
///     What a role can do with the vents.
/// </summary>
public enum BorVentMode
{
    /// <summary>No vents.</summary>
    None,

    /// <summary>Hide in a vent without moving to another one (TOU-Mira 1.7.9 Jester).</summary>
    Hide,

    /// <summary>Move between vents, as the impostors.</summary>
    Full,
}
