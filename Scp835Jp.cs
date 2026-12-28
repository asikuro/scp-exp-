using System.Collections.Generic;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>
/// Coś, co zabija personel Fundacji w ciemności. W ciemności jest niewidoczne, w świetle słabe.
/// Po ofiarach zostaje tylko krew.
/// </summary>
public sealed class Scp835Jp : CustomScp
{
    private static readonly Dictionary<Player, float> RecentVictims = new();

    private bool _inDarkness;
    private float _blackoutReadyAt;
    private float _blackoutEndsAt;
    private float _teleportReadyAt;
    private float _strikeReadyAt;

    private static Scp835JpConfig Cfg => Plugin.Cfg.Scp835Jp;

    public override string DisplayName => "SCP-835-JP";

    public override string Intro => "Polujesz tylko na personel Fundacji: naukowców, ochronę i MTF.\nW ciemności jesteś niewidoczny. [ALT] zgaś światła wszędzie i bij mocniej. [PPM/T] teleport po HCZ, a w ciemnościach wszędzie.";

    public override RoleTypeId BaseRole => RoleTypeId.Tutorial;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    // Klasy D i Rebelii nie atakuje, więc bez personelu nie ma po co przedłużać rundy.
    public override bool HoldsRound => Player.ReadyList.Any(IsStaff);

    /// <summary>Usuwa ciało ofiary i zostawia plamę krwi.</summary>
    public static bool TryErase(Player victim)
    {
        if (!RecentVictims.TryGetValue(victim, out float time))
            return false;

        RecentVictims.Remove(victim);
        if (Time.time - time > 1f)
            return false;

        if (Physics.Raycast(victim.Position, Vector3.down, out RaycastHit ground, 3f, LayerMask.GetMask("Default")))
        {
            PrimitiveObjectToy stain = ToyFactory.Fixed(
                PrimitiveType.Cylinder, ground.point + (Vector3.up * 0.01f), Quaternion.identity,
                new Vector3(1.5f, 0.005f, 1.5f), new Color(0.25f, 0f, 0f), false);
            ScpManager.RunLater(90f, () => ToyFactory.Remove(stain));
        }

        return true;
    }

    public override void OnSpawned()
    {
        EnableNamedEffect("SilentWalk", 10);
        if (Player.AddItem(ItemType.SCP1509) is Scp1509Item blade)
        {
            blade.EquippedHS = 0f;
            Player.CurrentItem = blade;
        }
    }

    public override void OnFrame() => _inDarkness = Player.Room is { } room && IsDark(room);

    public override bool IsVisibleTo(Player observer)
    {
        if (!_inDarkness || !observer.IsAlive || ScpManager.IsScpSide(observer))
            return true;

        // Zapalona latarka w ręce wyciąga to z mroku.
        return observer.IsWithin(Player, 8f) && observer.CurrentItem is LightItem { IsEmitting: true };
    }

    public override void OnAbility()
    {
        if (Time.time < _blackoutReadyAt)
            return;

        Map.TurnOffLights(Cfg.BlackoutTime);
        _blackoutEndsAt = Time.time + Cfg.BlackoutTime;
        _blackoutReadyAt = Time.time + Cfg.BlackoutCooldown;
        Notify("<color=#8080ff>Cała placówka tonie w mroku.</color>");
    }

    public override void OnSecondAbility()
    {
        if (Time.time < _teleportReadyAt)
            return;

        // Po zgaszeniu świateł cień sięga wszędzie, normalnie tylko w obrębie HCZ.
        bool everywhere = Time.time < _blackoutEndsAt;
        if (!everywhere && Player.Zone != FacilityZone.HeavyContainment)
        {
            Notify("Poza HCZ teleportujesz się tylko po zgaszeniu świateł.");
            return;
        }

        Player? target = Player.ReadyList
            .Where(p => IsStaff(p) && p.Room != null && (everywhere || p.Zone == FacilityZone.HeavyContainment))
            .OrderBy(_ => Random.value)
            .FirstOrDefault();
        Vector3? destination = target != null ? SpawnPoints.Behind(target, 2f) : SpawnPoints.Random(FacilityZone.HeavyContainment);
        if (destination == null)
            return;

        Player.Position = destination.Value;
        _teleportReadyAt = Time.time + Cfg.TeleportInterval;
        _strikeReadyAt = Time.time + Cfg.StrikeDelay;
        target?.SendHint("<color=#8080a0>Nie jesteś tu sam.</color>", 3f);
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (!IsStaff(ev.Player) || Time.time < _strikeReadyAt)
        {
            ev.IsAllowed = false;
            return;
        }

        RecentVictims[ev.Player] = Time.time;
        if (damage == null)
            return;

        damage.Damage = _inDarkness ? Cfg.DarkDamage : Cfg.LightDamage;
        if (Time.time < _blackoutEndsAt)
            damage.Damage *= Cfg.BlackoutDamageMultiplier;
    }

    protected override string GetHud()
    {
        string state = _inDarkness ? "<color=#8080ff>CIEMNOŚĆ</color>" : "<color=#ffe080>ŚWIATŁO: widzą cię</color>";
        string blackout = Time.time < _blackoutEndsAt
            ? $"<color=#ff5050>ZACIEMNIENIE: {Mathf.CeilToInt(_blackoutEndsAt - Time.time)} s</color>"
            : Cooldown("Zaciemnienie", _blackoutReadyAt);
        return $"{state}   {blackout}   {Cooldown(Time.time < _blackoutEndsAt ? "Teleport wszędzie" : "Teleport HCZ", _teleportReadyAt, "PPM/T")}";
    }

    private static bool IsStaff(Player player) =>
        ScpManager.IsHumanTarget(player) && player.Team is Team.FoundationForces or Team.Scientists;

    private static bool IsDark(Room room) => room.LightController is { LightsEnabled: false };
}
