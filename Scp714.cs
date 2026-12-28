using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using UnityEngine;

namespace ScpExpansion.Items;

/// <summary>Jadeitowy pierścień: chroni umysł, ale wyczerpuje, aż noszący zaśnie.</summary>
public sealed class Scp714 : CustomItem
{
    private readonly Dictionary<Player, float> _wornSince = new();

    private static Scp714Config Cfg => Plugin.Cfg.Scp714;

    public override string Id => "714";

    public override string Description => "Jadeitowy pierścień. Użyj, aby założyć lub zdjąć.\nChroni umysł, ale odbiera siły.";

    protected override ItemType BaseItem => Cfg.BaseItem;

    protected override int Amount => Cfg.Amount;

    public bool IsWorn(Player player) => player != null && _wornSince.ContainsKey(player);

    /// <summary>Mnożnik wpływów mentalnych, np. bezsenności SCP-966.</summary>
    public float MentalFactor(Player player) => IsWorn(player) ? Cfg.MentalEffect : 1f;

    public override void OnUsing(PlayerUsingItemEventArgs ev)
    {
        ev.IsAllowed = false;
        if (IsWorn(ev.Player))
        {
            TakeOff(ev.Player, "Zdejmujesz pierścień. Myśli wracają na miejsce.");
            return;
        }

        _wornSince[ev.Player] = Time.time;
        ev.Player.SendHint("<color=#50c080>Pierścień dopasowuje się do palca. Ogarnia cię zmęczenie.</color>", 4f);
    }

    public override void OnDropping(PlayerDroppingItemEventArgs ev)
    {
        if (IsWorn(ev.Player))
            TakeOff(ev.Player, "Zdejmujesz pierścień.");
    }

    public override void OnSecond()
    {
        foreach (Player player in _wornSince.Keys.ToArray())
        {
            if (player.IsDestroyed || !player.IsAlive || !player.Items.Any(Is))
            {
                _wornSince.Remove(player);
                continue;
            }

            float worn = Time.time - _wornSince[player];
            player.ApplyEffect<Slowness>(Cfg.Slowness, 2.5f);
            player.ApplyEffect<Exhausted>(1, 2.5f);

            if (worn >= Cfg.SleepAt)
            {
                player.EnableEffect<Blindness>(255, 5f);
                player.EnableEffect<Ensnared>(1, 5f);
                TakeOff(player, "Zasypiasz. Pierścień zsuwa się z palca.");
            }
            else if (worn >= Cfg.DrowsyAt)
            {
                player.ApplyEffect<Blurred>(1, 2.5f);
            }
        }
    }

    public override void ClearPlayer(Player player) => _wornSince.Remove(player);

    public override void Reset()
    {
        base.Reset();
        _wornSince.Clear();
    }

    private void TakeOff(Player player, string message)
    {
        _wornSince.Remove(player);
        player.SendHint($"<color=#50c080>{message}</color>", 4f);
    }
}
