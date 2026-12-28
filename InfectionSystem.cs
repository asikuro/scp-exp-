using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using ScpExpansion.Items;
using ScpExpansion.Roles;
using UnityEngine;

namespace ScpExpansion.Systems;

/// <summary>Zakażenie SCP-610 w skali 0-100. Przy 100 ofiara umiera i wstaje jako SCP-610.</summary>
public static class InfectionSystem
{
    private const float ContagiousAt = 50f;

    private static readonly Dictionary<Player, float> Values = new();

    public static void Add(Player player, float amount)
    {
        if (!ScpManager.IsHumanTarget(player))
            return;

        float before = Values.TryGetValue(player, out float value) ? value : 0f;
        float after = Mathf.Min(100f, before + amount);
        Values[player] = after;

        if (Stage(after) > Stage(before))
            player.SendHint(Message(Stage(after)), 5f);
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
        Scp610Config cfg = Plugin.Cfg.Scp610;
        foreach (Player player in Values.Keys.ToArray())
        {
            if (player.IsDestroyed || !ScpManager.IsHumanTarget(player))
            {
                Values.Remove(player);
                continue;
            }

            // Ciepło przyspiesza zakażenie, więc ogień szkodzi ofierze podwójnie.
            Add(player, cfg.InfectionGrowth * (player.HasEffect<Burned>() ? cfg.HeatMultiplier : 1f));
            float value = Values[player];

            if (value >= 100f)
            {
                Convert(player);
                continue;
            }

            if (Stage(value) >= 2)
                player.ApplyEffect<Slowness>(10, 2.5f);
            if (Stage(value) >= 3)
                player.ApplyEffect<Concussed>(1, 2.5f);
            if (value < ContagiousAt)
                continue;

            // Zarażeni szukają pomocy i niechcący zarażają dotykiem.
            foreach (Player other in Player.ReadyList.Where(p => p != player && ScpManager.IsHumanTarget(p) && p.IsWithin(player, 1.3f)).ToArray())
                Add(other, 2f);
        }
    }

    private static void Convert(Player player)
    {
        Values.Remove(player);
        if (ScpManager.All.Count(scp => scp is Scp610) >= Plugin.Cfg.Scp610.MaxInstances)
        {
            player.Kill("Ciało pochłonięte przez SCP-610");
            return;
        }

        Vector3 position = player.Position;
        Scp427Item.Release(player);
        player.DropEverything();
        ScpManager.Spawn(player, new Scp610(true), position);
    }

    private static int Stage(float value) => value switch
    {
        >= 75f => 3,
        >= 40f => 2,
        > 0f => 1,
        _ => 0,
    };

    private static string Message(int stage) => stage switch
    {
        1 => "<color=#e0a080>Skóra zaczyna cię swędzieć...</color>",
        2 => "<color=#e07050>Na rękach i klatce piersiowej pojawiają się blizny. Rosną.</color>",
        _ => "<color=#ff4040>Blizny poruszają się pod skórą. Potrzebujesz SCP-500. Natychmiast.</color>",
    };
}
