using System.Collections.Generic;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using MapGeneration;
using ScpExpansion.Core;
using ScpExpansion.Systems;
using UnityEngine;

namespace ScpExpansion.Items;

/// <summary>Maska GP-5: noszący znika i trafia do innego miejsca, a po zdjęciu wraca dokładnie tam, gdzie ją założył.</summary>
public sealed class Scp1499 : CustomItem
{
    private readonly Dictionary<Player, Visit> _visits = new();
    private readonly Dictionary<Player, float> _readyAt = new();
    private readonly OtherPlace _place = new();

    private static Scp1499Config Cfg => Plugin.Cfg.Scp1499;

    public override string Id => "1499";

    public override string Description => "Radziecka maska GP-5. Użyj, aby założyć lub zdjąć.\nW masce znikasz, ale nie jesteś tam sam.";

    protected override ItemType BaseItem => Cfg.BaseItem;

    protected override int Amount => Cfg.Amount;

    // Miejsce musi istnieć u klientów, zanim ktoś się do niego przeniesie.
    protected override void OnRegistered() => _place.Build();

    public override void OnUsing(PlayerUsingItemEventArgs ev)
    {
        ev.IsAllowed = false;
        Player player = ev.Player;
        ushort serial = ev.UsableItem.Serial;

        if (_visits.ContainsKey(player))
        {
            TakeOff(player);
            return;
        }

        if (_readyAt.TryGetValue(player, out float readyAt) && Time.time < readyAt)
        {
            player.SendHint($"Musisz złapać oddech ({Mathf.CeilToInt(readyAt - Time.time)} s).", 2f);
            return;
        }

        // Blokuje wielokrotne założenie w trakcie sekundy, po której maska zaczyna działać.
        _readyAt[player] = Time.time + 1.5f;
        player.SendHint("Zapinasz maskę...", 1f);
        ScpManager.RunLater(1f, () => PutOn(player, serial));
    }

    public override void OnDropping(PlayerDroppingItemEventArgs ev)
    {
        if (!_visits.TryGetValue(ev.Player, out Visit visit) || visit.Serial != ev.Item.Serial)
            return;

        ev.IsAllowed = false;
        TakeOff(ev.Player);
    }

    // Ciało i ekwipunek wracają, zamiast przepaść w niedostępnym miejscu.
    public override void OnDying(Player player)
    {
        if (!_visits.TryGetValue(player, out Visit visit))
            return;

        _visits.Remove(player);
        player.Position = visit.ReturnPosition;
    }

    public override void OnFrame()
    {
        if (_visits.Count > 0)
            _place.MoveEntities(HuntedPlayers().ToArray(), Cfg.EntitySpeed * 0.1f);
    }

    public override void OnSecond()
    {
        foreach (Player player in _visits.Keys.ToArray())
        {
            if (player.IsDestroyed || !player.IsAlive)
            {
                _visits.Remove(player);
                continue;
            }

            ushort serial = _visits[player].Serial;
            if (player.Items.All(item => item.Serial != serial))
                TakeOff(player);
        }

        foreach (Player player in HuntedPlayers().ToArray())
        {
            Visit visit = _visits[player];
            if (!visit.Warned)
            {
                visit.Warned = true;
                player.SendHint("<color=#ff5050>Zgrzytliwy dźwięk. Coś cię zauważyło.</color>", 4f);
            }

            if (_place.IsTouchingEntity(player.Position))
                player.Damage(Cfg.EntityDamage, "Rozszarpany przez SCP-1499-1");
        }
    }

    public override void ClearPlayer(Player player)
    {
        _visits.Remove(player);
        _readyAt.Remove(player);
    }

    public override void Reset()
    {
        base.Reset();
        _visits.Clear();
        _readyAt.Clear();
        _place.Forget();
    }

    private IEnumerable<Player> HuntedPlayers() =>
        _visits.Where(pair => Time.time - pair.Value.Since > Cfg.EntitiesAttackAfter).Select(pair => pair.Key);

    private void PutOn(Player player, ushort serial)
    {
        if (player.IsDestroyed || !player.IsAlive || _visits.ContainsKey(player) || player.CurrentItem?.Serial != serial)
            return;

        if (Elevator.List.Any(elevator => elevator.WorldSpaceBounds.Contains(player.Position)))
        {
            player.SendHint("Maska nie zadziała w ruchomej windzie.", 3f);
            return;
        }

        _visits[player] = new Visit(serial, player.Position, Time.time);
        player.Position = _place.RandomPoint();
        player.SendHint("Czarne wieże po horyzont. Nikt w placówce już cię nie widzi.", 5f);
    }

    private void TakeOff(Player player)
    {
        Visit visit = _visits[player];
        _visits.Remove(player);
        _readyAt[player] = Time.time + Cfg.Cooldown;
        player.Position = visit.ReturnPosition;

        if (Warhead.IsDetonated && Room.GetRoomAtPosition(visit.ReturnPosition)?.Zone != FacilityZone.Surface)
            player.Kill("Wrócił do placówki, której już nie ma");
    }

    private sealed class Visit(ushort serial, Vector3 returnPosition, float since)
    {
        public ushort Serial { get; } = serial;

        public Vector3 ReturnPosition { get; } = returnPosition;

        public float Since { get; } = since;

        public bool Warned { get; set; }
    }
}
