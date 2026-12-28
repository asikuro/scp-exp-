using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ScpExpansion.Core;

public static class PlayerExtensions
{
    private static readonly int SightMask = LayerMask.GetMask("Default", "Door");

    public static bool IsWithin(this Player player, Player other, float range) =>
        (player.Position - other.Position).sqrMagnitude <= range * range;

    public static bool HasLineOfSight(this Player player, Player other) =>
        !Physics.Linecast(player.Camera.position, other.Camera.position, SightMask);

    /// <summary>Nakłada efekt, ale nie osłabia silniejszego, który gracz już ma z innego źródła.</summary>
    public static void ApplyEffect<T>(this Player player, byte intensity, float duration)
        where T : StatusEffectBase
    {
        if (player.TryGetEffect(out T? effect) && effect!.Intensity > intensity)
            return;

        player.EnableEffect<T>(intensity, duration);
    }
}
