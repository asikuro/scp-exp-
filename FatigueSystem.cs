using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using ScpExpansion.Items;
using UnityEngine;

namespace ScpExpansion.Systems;

/// <summary>Bezsenność wywoływana przez SCP-966 w skali 0-100.</summary>
public static class FatigueSystem
{
    private const float EffectDuration = 2.5f;

    private static readonly Dictionary<Player, float> Values = new();

    public static float Get(Player player) => Values.TryGetValue(player, out float value) ? value : 0f;

    public static void Add(Player player, float amount)
    {
        amount *= CustomItems.Ring.MentalFactor(player);
        float before = Get(player);
        float after = Mathf.Min(100f, before + amount);
        Values[player] = after;

        if (Stage(after) > Stage(before))
            player.SendHint(Message(Stage(after)), 4f);
    }

    public static void Reduce(Player player, float amount)
    {
        if (!Values.TryGetValue(player, out float value))
            return;

        if (value <= amount)
            Values.Remove(player);
        else
            Values[player] = value - amount;
    }

    public static void Clear(Player player) => Values.Remove(player);

    public static void Reset() => Values.Clear();

    public static void OnSecond()
    {
        foreach (Player player in Values.Keys.ToArray())
        {
            if (player.IsDestroyed || !player.IsAlive)
            {
                Values.Remove(player);
                continue;
            }

            int stage = Stage(Get(player));
            if (stage >= 1)
                player.ApplyEffect<Exhausted>(1, EffectDuration);
            if (stage >= 2)
                player.ApplyEffect<Slowness>(15, EffectDuration);
            if (stage >= 3)
                player.ApplyEffect<Concussed>(1, EffectDuration);

            Reduce(player, Plugin.Cfg.Scp966.FatigueDecay);
        }
    }

    private static int Stage(float value) => value switch
    {
        >= 85f => 3,
        >= 60f => 2,
        >= 30f => 1,
        _ => 0,
    };

    private static string Message(int stage) => stage switch
    {
        1 => "<color=#c9a0ff>Powieki zaczynają ci ciążyć...</color>",
        2 => "<color=#a060ff>Nie pamiętasz, kiedy ostatnio spałeś. Nogi odmawiają posłuszeństwa.</color>",
        _ => "<color=#ff5050>Coś stoi tuż obok ciebie. Nie masz siły uciekać.</color>",
    };
}
