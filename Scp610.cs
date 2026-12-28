using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using ScpExpansion.Systems;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>„Ciało, które nienawidzi”: zaraża dotykiem i może się zakorzenić.</summary>
public sealed class Scp610 : CustomScp
{
    private readonly bool _converted;
    private bool _rooted;
    private float _toggleReadyAt;

    public Scp610()
    {
    }

    /// <param name="converted">True dla ofiary, która właśnie wstała po zakażeniu.</param>
    public Scp610(bool converted)
    {
        _converted = converted;
    }

    private static Scp610Config Cfg => Plugin.Cfg.Scp610;

    public override string DisplayName => "SCP-610";

    public override string Intro => "Twoje ciosy zarażają. Zakażeni z czasem dołączą do ciebie.\n[ALT] zakorzeń się: leczysz się i zarażasz wszystkich w pobliżu.";

    public override RoleTypeId BaseRole => RoleTypeId.Scp0492;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    public override bool KeepPosition => _converted;

    public override void OnSpawned()
    {
        // Funkcje życiowe najpierw ustają, dopiero potem ciało wstaje.
        if (_converted)
            Player.EnableEffect<Ensnared>(1, 4f);
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (damage != null)
            damage.Damage = Cfg.AttackDamage;
        InfectionSystem.Add(ev.Player, Cfg.AttackInfection);
    }

    public override void OnAbility()
    {
        if (Time.time < _toggleReadyAt)
            return;

        _toggleReadyAt = Time.time + 2f;
        _rooted = !_rooted;
        if (_rooted)
            Player.EnableEffect<Ensnared>();
        else
            Player.DisableEffect<Ensnared>();
        Notify(_rooted ? "Zapuszczasz korzenie." : "Odrywasz się od podłogi.");
    }

    public override void OnSecond()
    {
        if (!_rooted)
            return;

        if (Player.Health < Player.MaxHealth)
            Player.Heal(Cfg.RootRegeneration);

        foreach (Player human in Player.ReadyList
            .Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.RootRange) && Player.HasLineOfSight(p)).ToArray())
        {
            InfectionSystem.Add(human, Cfg.RootInfection);
        }
    }

    protected override string GetHud() =>
        _rooted ? "<color=#ff5050>[ALT] ZAKORZENIONY</color>" : Cooldown("Zakorzenienie", _toggleReadyAt);
}
