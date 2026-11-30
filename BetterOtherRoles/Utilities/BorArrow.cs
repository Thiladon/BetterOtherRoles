using BetterOtherRoles.Assets;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Utilities;

/// <summary>
///     Arrow on the edge of the screen pointing to a place, for the local player (BetterOtherRoles 1.7.1 Arrow: its
///     sprite, the game's ArrowBehaviour). Destroyed with <see cref="Destroy"/>, or with the scene.
/// </summary>
public sealed class BorArrow
{
    private readonly GameObject _object;
    private readonly ArrowBehaviour _behaviour;

    // Size of the arrow on the edge of the screen (the game grows it to MaxScale once the target is off screen).
    private const float DefaultMaxScale = 0.5f;

    public BorArrow(Color color, float maxScale = DefaultMaxScale)
    {
        _object = new GameObject("BorArrow") { layer = LayerMask.NameToLayer("UI") };
        var image = _object.AddComponent<SpriteRenderer>();
        image.sprite = BorAssets.Arrow.LoadAsset();
        BorSpriteUtils.KeepLoaded(image.sprite);
        image.color = color;

        _behaviour = _object.AddComponent<ArrowBehaviour>();
        _behaviour.image = image;
        _behaviour.MaxScale = maxScale;
    }

    /// <summary>
    ///     Points the arrow to a place.
    /// </summary>
    /// <param name="target">The place, in the world.</param>
    public void Update(Vector3 target)
    {
        if (!_object) return;

        _behaviour.target = target;
        _behaviour.Update();
    }

    /// <summary>
    ///     Destroys the arrow.
    /// </summary>
    public void Destroy()
    {
        if (_object) Object.Destroy(_object);
    }
}
