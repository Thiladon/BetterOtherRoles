using System.Collections;
using BetterOtherRoles.Assets;
using MiraAPI.Utilities.Assets;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BetterOtherRoles.Modules.Meeting;

/// <summary>
///     Death animation on a line of the meeting (TOU-Mira 1.7.9 CustomTouMurderRpcs.CoAnimateDeath): the player is shot,
///     with blood, in the color of the player, then the line is set dead. Three animations of TOU-Mira (shot in the
///     front, from the right, in the body); their frames are rebuilt in sheets of 296 x 172 pixels at 12 frames per
///     second (Resources/MeetingDeath).
/// </summary>
public static class BorMeetingDeathAnimation
{
    private const int FrameWidth = 296;
    private const int FrameHeight = 172;
    private const float FrameTime = 1f / 12f;

    // Under this number of living players, the animation starts at once (TOU-Mira 1.7.9).
    private const int InstantUnderAlive = 6;

    private static readonly Animation[] Animations =
    [
        new(BorAssets.MeetingDeathFrontPlayer, BorAssets.MeetingDeathFrontBlood, 15),
        new(BorAssets.MeetingDeathRightPlayer, BorAssets.MeetingDeathRightBlood, 15),
        new(BorAssets.MeetingDeathBodyPlayer, BorAssets.MeetingDeathBodyBlood, 16),
    ];

    /// <summary>
    ///     Gets a random animation, chosen by the killer and sent to everyone.
    /// </summary>
    /// <returns>The id of the animation.</returns>
    public static byte RandomId() => (byte)Random.RandomRangeInt(0, Animations.Length);

    /// <summary>
    ///     Plays an animation on the line of a player who just died in the meeting.
    /// </summary>
    /// <param name="playerId">The dead player.</param>
    /// <param name="id">The animation.</param>
    public static void Play(byte playerId, byte id)
    {
        var meeting = MeetingHud.Instance;
        if (!meeting) return;

        var area = meeting.playerStates.FirstOrDefault(x => x && x.PlayerId == playerId);
        if (!area)
        {
            Info($"[MeetingDeath] No line for player {playerId}: no animation");
            return;
        }

        Info($"[MeetingDeath] Animation {id} on the line of player {playerId}");
        Coroutines.Start(CoAnimate(area!, Animations[Math.Min(id, Animations.Length - 1)]));
    }

    private static IEnumerator CoAnimate(PlayerVoteArea area, Animation animation)
    {
        // A frame later: the line is set dead (cross, overlay) by the murder in the same frame.
        yield return null;
        if (!area) yield break;

        area.Overlay.gameObject.SetActive(false);
        area.XMark.gameObject.SetActive(false);

        var root = new GameObject("BorMeetingDeath") { layer = area.gameObject.layer };
        root.transform.SetParent(area.transform, false);
        root.transform.localPosition = new Vector3(-0.8f, 0f, 0f);
        root.transform.localScale = new Vector3(0.375f, 0.375f, 1f);
        var body = root.AddComponent<SpriteRenderer>();
        body.material = area.PlayerIcon.cosmetics.currentBodySprite.BodySprite.material;
        PlayerMaterial.SetColors(area.PlayerIcon.ColorId, body);

        var bloodObject = new GameObject("Blood") { layer = area.gameObject.layer };
        bloodObject.transform.SetParent(root.transform, false);
        bloodObject.transform.localPosition = new Vector3(0f, 0f, -1f);
        var blood = bloodObject.AddComponent<SpriteRenderer>();
        root.SetActive(false);

        var alive = GameData.Instance ? GameData.Instance.AllPlayers.ToArray().Count(x => !x.IsDead && !x.Disconnected) : 0;
        yield return new WaitForSeconds(alive < InstantUnderAlive ? 0.01f : Random.Range(0.4f, 1.1f));
        if (!area || !root) yield break;

        area.PlayerIcon.gameObject.SetActive(false);
        root.SetActive(true);
        var bodyFrames = GetFrames(animation.Player, animation.Frames);
        var bloodFrames = GetFrames(animation.Blood, animation.Frames);
        for (var frame = 0; frame < animation.Frames; frame++)
        {
            if (!root) yield break;

            body.sprite = bodyFrames[frame];
            blood.sprite = bloodFrames[frame];
            if (frame == 1)
                PlayKillSound((byte)area.PlayerId);

            yield return new WaitForSeconds(FrameTime);
        }

        if (root)
            Object.Destroy(root);

        if (!area) yield break;

        // The player shows again under the cross, as on any dead line.
        area.PlayerIcon.gameObject.SetActive(true);
        area.Overlay.gameObject.SetActive(true);
        area.XMark.gameObject.SetActive(true);
        if (MeetingHud.Instance)
            SoundManager.Instance.PlaySound(MeetingHud.Instance.MeetingIntro.PlayerDeadSound, false);
    }

    private static void PlayKillSound(byte playerId)
    {
        var info = GameData.Instance.GetPlayerById(playerId);
        if (info != null && info.Object && info.Object.KillSfx)
            SoundManager.Instance.PlaySound(info.Object.KillSfx, false);
    }

    // The frames of a sheet; sprites made again when the game unloaded them.
    private static Sprite[] GetFrames(LoadableAsset<Sprite> sheet, int count)
    {
        var texture = sheet.LoadAsset().texture;
        var frames = new Sprite[count];
        for (var frame = 0; frame < count; frame++)
            frames[frame] = Sprite.Create(texture, new Rect(frame * FrameWidth, 0f, FrameWidth, FrameHeight), new Vector2(0.5f, 0.5f), 100f);

        return frames;
    }

    private sealed record Animation(LoadableAsset<Sprite> Player, LoadableAsset<Sprite> Blood, int Frames);
}
