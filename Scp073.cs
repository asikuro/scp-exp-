using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>„Kain”: pasywny obiekt SCP. Inne SCP go nie atakują, a on nie atakuje nikogo. Każda krzywda, którą ktoś próbuje mu zrobić, wraca do sprawcy.</summary>
public sealed class Scp073 : CustomScp
{
    private float _memoryReadyAt;

    private static Scp073Config Cfg => Plugin.Cfg.Scp073;

    public override string DisplayName => "SCP-073";

    public override string Intro => "Jesteś Kain, pasywny SCP. Nie używasz przemocy, a inne SCP cię nie atakują.\nObrażenia wracają do atakującego. [ALT] pamięć: gdzie są wszyscy. Nie możesz uciec z placówki.";

    public override RoleTypeId BaseRole => RoleTypeId.Tutorial;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    // Jest pasywny: może nosić karty i leki, ale nie broń.
    public override bool CanPickUp(Pickup pickup) => !IsWeapon(pickup.Category);

    public override bool CanDrop(Item item) => true;

    public override void OnSpawned() => Player.AddItem(ItemType.KeycardScientist);

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage) => ev.IsAllowed = false;

    public override void OnHurting(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (ev.Attacker == null || ev.Attacker == ev.Player)
            return;

        ev.IsAllowed = false;

        // Wartość ujemna oznacza natychmiastowe zabicie, np. przez SCP-173.
        float amount = damage is { Damage: > 0f } ? damage.Damage : Cfg.MaxReflect;
        ev.Attacker.Damage(Mathf.Min(amount, Cfg.MaxReflect) * Cfg.ReflectMultiplier, "Własny cios, odbity przez SCP-073");
    }

    public override void OnAbility()
    {
        if (Time.time < _memoryReadyAt)
            return;

        _memoryReadyAt = Time.time + Cfg.MemoryCooldown;
        string[] zones = Player.ReadyList
            .Where(p => p != Player && p.IsAlive)
            .GroupBy(ZoneName)
            .Select(zone => $"<b>{zone.Key}:</b> " + string.Join(", ", zone
                .OrderBy(p => (p.Position - Player.Position).sqrMagnitude)
                .Select(p => $"<color={(ScpManager.IsScpSide(p) ? "#ff5050" : "#ffffff")}>{p.DisplayName} {Vector3.Distance(p.Position, Player.Position):0} m</color>")))
            .ToArray();

        Notify(zones.Length == 0 ? "Nie ma tu nikogo poza tobą." : $"<size=17>{string.Join("\n", zones)}</size>", 12f);
    }

    protected override string GetHud() => Cooldown("Pamięć fotograficzna", _memoryReadyAt);

    private static bool IsWeapon(ItemCategory category) =>
        category is ItemCategory.Firearm or ItemCategory.SpecialWeapon or ItemCategory.Grenade;

    private static string ZoneName(Player player) => player.Zone switch
    {
        FacilityZone.LightContainment => "LCZ",
        FacilityZone.HeavyContainment => "HCZ",
        FacilityZone.Entrance => "Strefa wejściowa",
        FacilityZone.Surface => "Powierzchnia",
        _ => "Miejsce nieznane",
    };
}
