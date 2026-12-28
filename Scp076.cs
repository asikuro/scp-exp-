using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using UnityEngine;
using PrimitiveFlags = AdminToys.PrimitiveFlags;

namespace ScpExpansion.Roles;

/// <summary>"Able": szybki szermierz, który wpada w szał na widok człowieka i wraca z sarkofagu.</summary>
public sealed class Scp076 : CustomScp
{
    private readonly int _revivesUsed;
    private PrimitiveObjectToy? _sarcophagus;
    private Vector3 _home;
    private bool _raging;
    private float _rageEndsAt;
    private float _rageReadyAt;
    private float _breachReadyAt;

    public Scp076()
    {
    }

    private Scp076(int revivesUsed, PrimitiveObjectToy? sarcophagus)
    {
        _revivesUsed = revivesUsed;
        _sarcophagus = sarcophagus;
    }

    private static Scp076Config Cfg => Plugin.Cfg.Scp076;

    public override string DisplayName => "SCP-076-2";

    public override string Intro => "Jesteś po stronie SCP. Widok człowieka wywołuje szał.\n[ALT] wyważ drzwi, na które patrzysz.";

    public override RoleTypeId BaseRole => RoleTypeId.Tutorial;

    public override float MaxHealth => Cfg.MaxHealth;

    public override float StartHealth => _revivesUsed == 0 ? MaxHealth : MaxHealth * Mathf.Clamp(Cfg.ReviveHealth, 0.05f, 1f);

    public override bool IsScpSide => true;

    public override bool HoldsRound => true;

    public override void OnSpawned()
    {
        _home = Player.Position;
        if (_sarcophagus is not { IsDestroyed: false })
            _sarcophagus = CreateSarcophagus(_home);

        if (Player.AddItem(ItemType.SCP1509) is Scp1509Item blade)
        {
            blade.EquippedHS = 0f;
            Player.CurrentItem = blade;
        }

        Player.EnableEffect<MovementBoost>(Cfg.BaseSpeedBoost);

        if (_revivesUsed > 0)
            Server.SendBroadcast("<color=#ff3030>Sarkofag SCP-076 otworzył się ponownie.</color>", 6);
    }

    public override void OnRemoved(bool died)
    {
        if (Player is { IsDestroyed: false, IsAlive: true })
        {
            Player.DisableEffect<MovementBoost>();
            Player.DisableEffect<DamageReduction>();
        }

        if (!died || !IsReady || _revivesUsed >= Cfg.Revives || !Round.IsRoundInProgress)
        {
            DestroySarcophagus(_sarcophagus);
            return;
        }

        PrimitiveObjectToy? sarcophagus = _sarcophagus;
        int used = _revivesUsed + 1;
        ScpManager.ScheduleRevive(
            Player,
            Cfg.ReviveDelay,
            () => new Scp076(used, sarcophagus),
            _home,
            () => DestroySarcophagus(sarcophagus));
        Player.SendBroadcast($"Twoje ciało odtwarza się w sarkofagu. Powrót za {Cfg.ReviveDelay:0} s.", 8);
    }

    public override void OnSecond()
    {
        if (_raging)
        {
            if (Time.time >= _rageEndsAt)
                EndRage();
            return;
        }

        if (Time.time >= _rageReadyAt && Player.ReadyList.Any(p =>
                ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.RageTriggerRange) && Player.HasLineOfSight(p)))
        {
            StartRage();
        }
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (damage != null)
            damage.Damage = _raging ? Cfg.RageDamage : Cfg.BladeDamage;
    }

    public override void OnAbility()
    {
        if (Time.time < _breachReadyAt)
            return;

        Door? door = FindDoor();
        if (door == null || !TryBreach(door))
        {
            Notify("Tego nie da się wyważyć.");
            return;
        }

        _breachReadyAt = Time.time + Cfg.BreachCooldown;
    }

    protected override string GetHud()
    {
        string rage = _raging
            ? $"<color=#ff3030>SZAŁ: {Mathf.CeilToInt(_rageEndsAt - Time.time)} s</color>"
            : Time.time >= _rageReadyAt
                ? "<color=#ffb060>Szał gotowy</color>"
                : $"<color=#a0a0a0>Szał: {Mathf.CeilToInt(_rageReadyAt - Time.time)} s</color>";
        return $"{rage}   {Cooldown("Wywazenie", _breachReadyAt)}";
    }

    private static bool TryBreach(Door door)
    {
        switch (door)
        {
            case BreakableDoor breakable:
                return breakable.TryBreak();
            case { IsLocked: false }:
                door.IsOpened = true;
                return true;
            default:
                return false;
        }
    }

    private static PrimitiveObjectToy CreateSarcophagus(Vector3 position)
    {
        PrimitiveObjectToy toy = PrimitiveObjectToy.Create(
            position + (Vector3.down * 0.7f), Quaternion.identity, new Vector3(1.1f, 0.5f, 2.3f), null, false);
        toy.Type = PrimitiveType.Cube;
        toy.Color = new Color(0.04f, 0.04f, 0.05f, 1f);
        toy.Flags = PrimitiveFlags.Visible;
        toy.Spawn();
        return toy;
    }

    private static void DestroySarcophagus(PrimitiveObjectToy? toy)
    {
        if (toy is { IsDestroyed: false })
            toy.Destroy();
    }

    private void StartRage()
    {
        _raging = true;
        _rageEndsAt = Time.time + Cfg.RageDuration;
        Player.EnableEffect<MovementBoost>(Cfg.RageSpeedBoost);
        Player.EnableEffect<DamageReduction>(Cfg.RageDamageReduction);
        Notify("<color=#ff3030><b>SZAŁ</b></color>");
    }

    private void EndRage()
    {
        _raging = false;
        _rageReadyAt = Time.time + Cfg.RageCooldown;
        Player.EnableEffect<MovementBoost>(Cfg.BaseSpeedBoost);
        Player.DisableEffect<DamageReduction>();
    }

    private Door? FindDoor()
    {
        Vector3 eye = Player.Camera.position;
        Vector3 forward = Player.Camera.forward;

        return Door.List
            .Where(door => !door.IsDestroyed && !door.IsOpened && door is not ElevatorDoor
                && !CheckpointDoor.List.Any(checkpoint => checkpoint.SubDoors.Contains(door))
                && door is not BreakableDoor { IsBroken: true })
            .Select(door => new { Door = door, Offset = door.Position + Vector3.up - eye })
            .Where(x => x.Offset.sqrMagnitude < 3.5f * 3.5f && Vector3.Dot(forward, x.Offset.normalized) > 0.5f)
            .OrderBy(x => x.Offset.sqrMagnitude)
            .Select(x => x.Door)
            .FirstOrDefault();
    }
}
