using System.Collections;
using Reactor.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Utilities;

/// <summary>
///     Full screen flash of a color for the local player (BetterOtherRoles 1.7.1 Helpers.showFlash): the color fades
///     in, then out.
/// </summary>
public static class BorFlash
{
    /// <summary>
    ///     Shows a flash.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <param name="duration">How long it lasts, in seconds.</param>
    public static void Show(Color color, float duration = 1f)
    {
        Coroutines.Start(CoFlash(color, duration));
    }

    private static IEnumerator CoFlash(Color color, float duration)
    {
        var screen = HudManager.Instance ? HudManager.Instance.FullScreen : null;
        if (!screen) yield break;

        var wasActive = screen!.gameObject.activeSelf;
        screen.gameObject.SetActive(true);
        screen.enabled = true;
        for (var time = 0f; time < duration; time += Time.deltaTime)
        {
            if (!screen) yield break;

            var progress = time / duration;
            color.a = Mathf.Clamp01((progress < 0.5f ? progress : 1f - progress) * 2f * 0.75f);
            screen.color = color;
            yield return null;
        }

        if (!screen) yield break;

        screen.color = Color.clear;
        screen.gameObject.SetActive(wasActive);
    }
}
