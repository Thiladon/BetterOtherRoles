using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Bloody (BetterOtherRoles 1.7.1): its killer leaves a trail of blood, in the Bloody's color, for
///     <see cref="BloodyOptions.TrailDuration"/> seconds (a drop at each FixedUpdate, as in BetterOtherRoles, fading in
///     10 s, gray while everyone is camouflaged). Hidden from its own player until death with
///     <see cref="ModifierOptions.HiddenUntilDeath"/>.
///     Every client sees the murder (AfterMurderEvent): no RPC is needed, unlike BetterOtherRoles.
/// </summary>
[HarmonyPatch]
public sealed class BloodyModifier : BorGameModifier
{
    // How long a drop stays (BetterOtherRoles: 10 s).
    private const float DropDuration = 10f;

    // Killer id → (Bloody id, time left).
    private static readonly Dictionary<byte, (byte BloodyId, float TimeLeft)> Trails = [];

    public override string IdPart => "Bloody";

    public override IBorModifierOptions Options => OptionGroupSingleton<BloodyOptions>.Instance;

    public override bool HideOnUi => ModifierOptions.IsHidden(Player) || base.HideOnUi;

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        var killer = @event.Source;
        var target = @event.Target;
        if (!killer || !target || killer == target || !target.HasModifier<BloodyModifier>() || Trails.ContainsKey(killer.PlayerId)) return;

        var duration = OptionGroupSingleton<BloodyOptions>.Instance.TrailDuration.Value;
        Trails[killer.PlayerId] = (target.PlayerId, duration);
        Info($"[Bloody] {killer.Data.PlayerName} killed the Bloody {target.Data.PlayerName}: trail for {duration} s");
    }

    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro) Trails.Clear();
    }

    // BetterOtherRoles stops the trails at the meeting (MeetingPatch clears the active list).
    [RegisterEvent]
    public static void StartMeetingHandler(StartMeetingEvent @event) => Trails.Clear();

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    [HarmonyPostfix]
    public static void FixedUpdatePostfix(PlayerControl __instance)
    {
        if (Trails.Count == 0 || !__instance.AmOwner) return;

        foreach (var (killerId, trail) in Trails.ToArray())
        {
            var killer = GameData.Instance ? GameData.Instance.GetPlayerById(killerId)?.Object : null;
            var timeLeft = trail.TimeLeft - Time.fixedDeltaTime;
            if (!killer || killer!.Data == null || killer.Data.IsDead || trail.TimeLeft <= 0f)
            {
                Trails.Remove(killerId);
                continue;
            }

            Trails[killerId] = (trail.BloodyId, timeLeft);
            var bloody = GameData.Instance.GetPlayerById(trail.BloodyId);
            if (bloody) SpawnDrop(killer, bloody!);
        }
    }

    private static void SpawnDrop(PlayerControl killer, NetworkedPlayerInfo bloody)
    {
        var sprites = BorAssets.BloodDrops;
        var index = Random.Range(0, sprites.Length);
        var killerPosition = killer.transform.position;

        var drop = new GameObject($"Blood{index}");
        drop.transform.SetParent(killer.transform.parent);
        drop.transform.position = new Vector3(killerPosition.x, killerPosition.y, killerPosition.y / 1000f + 0.001f);
        drop.transform.Rotate(0f, 0f, Random.Range(0f, 360f));

        var renderer = drop.AddComponent<SpriteRenderer>();
        renderer.sprite = sprites[index].LoadAsset();
        BorSpriteUtils.KeepLoaded(renderer.sprite);
        renderer.material = HatManager.Instance.PlayerMaterial;
        PlayerMaterial.SetColors(bloody.DefaultOutfit.ColorId, renderer);

        var color = Palette.PlayerColors[bloody.DefaultOutfit.ColorId];
        HudManager.Instance.StartCoroutine(Effects.Lerp(DropDuration, (Action<float>)(progress =>
        {
            if (!renderer) return;

            var shown = BorCamouflager.IsActive || BorCamouflager.MushroomMixupActive() ? Palette.PlayerColors[6] : color;
            renderer.color = new Color(shown.r, shown.g, shown.b, Mathf.Clamp01(1f - progress));
            if (progress >= 1f) Object.Destroy(drop);
        })));
    }
}
