using System.Collections;
using HarmonyLib;
using Reactor.Utilities;
using Steamworks;
using UnityEngine;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     Dev builds only (<see cref="BetterOtherRolesPlugin.IsDevBuild"/>): test instances on the same Steam account ask
///     Steam for a ticket at the same time when they log in to Epic again (end game screen, EOSManager.OnSceneLoaded);
///     Steam refuses all but one (k_EResultDuplicateRequest) and the game sends the others to the main menu without
///     their Epic account (quick chat only). The request is made again after a random delay instead, a few times.
/// </summary>
[HarmonyPatch]
public static class DevLoginRetryPatches
{
    private const int MaxRetries = 5;

    private static int _retries;

    [HarmonyPatch(typeof(EOSManager), nameof(EOSManager.OnSteamEncryptedAppTicketLoginCallbackRetry))]
    [HarmonyPrefix]
    public static bool TicketPrefix(EOSManager __instance, EncryptedAppTicketResponse_t pCallback)
    {
        if (!BetterOtherRolesPlugin.IsDevBuild) return true;

        if (pCallback.m_eResult != EResult.k_EResultDuplicateRequest)
        {
            _retries = 0;
            return true;
        }

        if (_retries >= MaxRetries)
        {
            Warning($"[DevLogin] Steam ticket refused {_retries} times (duplicate request): the game gives up.");
            _retries = 0;
            return true;
        }

        _retries++;
        var delay = UnityEngine.Random.Range(1f, 4f);
        Info($"[DevLogin] Steam ticket refused (duplicate request, other instance): try {_retries} in {delay:F1}s.");
        Coroutines.Start(CoRetry(__instance, delay));
        return false;
    }

    private static IEnumerator CoRetry(EOSManager manager, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        Info($"[DevLogin] Retrying the Epic login now (manager alive: {(bool)manager})");
        if (manager)
            manager.RetryAuthAndLoginImpl(manager.successCallback, manager.onLoginFailedCallback);
    }
}
