using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using ScpExpansion.Systems;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace ScpExpansion.Roles;

/// <summary>„Trudny do zniszczenia gad”: regeneruje się i uodparnia na to, czym jest raniony.</summary>
public sealed class Scp682 : CustomScp
{
    private readonly Dictionary<string, float> _damageTaken = new();
    private bool _lastStandUsed;
    private float _lastHurt;
    private float _rageReadyAt;
    private float _rageEndsAt;
    private float _combatUntil;
    private float _nextAttackMove;
    private float _heightAboveFloor;
    private ScpModel? _model;

    private static Scp682Config Cfg => Plugin.Cfg.Scp682;

    public override string DisplayName => "SCP-682";

    public override string Intro => "Nienawidzisz wszystkiego, co żyje. Jesteś powolny, ale regenerujesz się i adaptujesz do broni.\n[ALT] szał.";

    public override RoleTypeId BaseRole => RoleTypeId.Scp939;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    public override void OnSpawned()
    {
        Player.Scale = Vector3.one * Cfg.ModelScale;
        Player.EnableEffect<Slowness>(Cfg.Slowness);

        _heightAboveFloor = 0.96f * Cfg.ModelScale;
        _model = Cfg.UseModel ? ScpModel.Create(Scp682Model.CreateSpec(Cfg.AppearanceSize), FindFeet()) : null;
        if (_model != null)
            EnableNamedEffect("Fade", 255);
    }

    public override void OnRemoved(bool died)
    {
        _model?.Destroy();
        _model = null;
    }

    public override void OnFrame()
    {
        if (_model == null)
            return;

        try
        {
            _model.Update(FindFeet(), Player.LookRotation.y, Time.time < _combatUntil, CanSeeModel);
        }
        catch (System.Exception ex)
        {
            // Bez modelu 682 musi wrócić do wyglądu z gry, inaczej byłby niewidzialny.
            Logger.Error(ex);
            _model.Destroy();
            _model = null;
            EnableNamedEffect("Fade", 0);
        }
    }

    public override void OnSecond()
    {
        // Silniejsze, czasowe spowolnienie po wygaśnięciu zabiera ze sobą to stałe.
        if (!Player.HasEffect<Slowness>())
            Player.EnableEffect<Slowness>(Cfg.Slowness);

        if (Player.Health < Player.MaxHealth)
            Player.Heal(Time.time - _lastHurt > 8f ? Cfg.RestRegeneration : Cfg.Regeneration);
    }

    public override void OnAbility()
    {
        if (Time.time < _rageReadyAt)
            return;

        _rageEndsAt = Time.time + Cfg.RageDuration;
        _rageReadyAt = Time.time + Cfg.RageCooldown;
        Player.EnableEffect<MovementBoost>(Cfg.RageSpeedBoost, Cfg.RageDuration);
        _model?.Play(ModelMove.Special);
        Notify("<color=#ff3030><b>...obrzydliwe...</b></color>");

        foreach (Player human in Player.ReadyList.Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, 12f)).ToArray())
        {
            human.ApplyEffect<Concussed>(1, 4f);
            human.SendHint("<color=#ff5050>Ryk SCP-682 miesza ci w głowie.</color>", 3f);
        }
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        _combatUntil = Time.time + 6f;
        if (Time.time >= _nextAttackMove)
        {
            // Jeden cios może trafić kilka osób, a animacja ma się odtworzyć raz.
            _nextAttackMove = Time.time + 1f;
            _model?.Play(Random.value < 0.25f ? ModelMove.Attack2 : ModelMove.Attack1);
        }

        if (damage is { Damage: > 0f })
            damage.Damage *= Cfg.DamageMultiplier;
    }

    public override void OnHurting(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        _lastHurt = Time.time;
        _combatUntil = Time.time + 6f;

        // Wartość ujemna to natychmiastowe zabicie (np. komendą), którego nie zmniejszamy.
        if (damage is not { Damage: > 0f } || damage is WarheadDamageHandler)
            return;

        string source = SourceOf(ev, damage);
        float resistance = Resistance(source);
        _damageTaken[source] = (_damageTaken.TryGetValue(source, out float total) ? total : 0f) + damage.Damage;
        damage.Damage *= (1f - Mathf.Clamp01(Cfg.WeaponResistance)) * (1f - resistance);
    }

    public override void OnDying(PlayerDyingEventArgs ev)
    {
        bool unstoppable = ev.DamageHandler is WarheadDamageHandler || ev.DamageHandler is StandardDamageHandler { Damage: < 0f };
        if (_lastStandUsed || unstoppable || Cfg.LastStandHealth <= 0f)
            return;

        // W artykule porusza się i mówi mimo zniszczenia 87% ciała.
        _lastStandUsed = true;
        ev.IsAllowed = false;
        Player.Health = MaxHealth * Mathf.Clamp01(Cfg.LastStandHealth);
        Player.EnableEffect<Slowness>(50, 5f);
        Notify("<color=#ff3030>87% ciała zniszczone. To nie wystarczy.</color>", 5f);
    }

    /// <summary>
    /// SCP-939 ma inną wysokość postaci niż człowiek, więc odległość od podłogi mierzymy, gdy stoi,
    /// i używamy jej też w skoku.
    /// </summary>
    private Vector3 FindFeet()
    {
        bool standing = Mathf.Abs(Player.Velocity.y) < 0.1f;
        if (standing && Physics.Raycast(Player.Position, Vector3.down, out RaycastHit floor, 2f, LayerMask.GetMask("Default")))
            _heightAboveFloor = floor.distance;

        return Player.Position + (Vector3.down * _heightAboveFloor);
    }

    // Sam gracz i ktoś, kto patrzy jego oczami, mieliby model na twarzy.
    private bool CanSeeModel(Player observer) =>
        observer != Player && observer.CurrentlySpectating != Player;

    protected override string GetHud()
    {
        string rage = Time.time < _rageEndsAt ? "<color=#ff3030>SZAŁ</color>" : Cooldown("Szał", _rageReadyAt);
        if (_damageTaken.Count == 0)
            return rage;

        string strongest = _damageTaken.OrderByDescending(pair => pair.Value).First().Key;
        return $"{rage}   <color=#9fd0ff>Adaptacja: {strongest} {Resistance(strongest) * 100f:0}%</color>";
    }

    private static string SourceOf(PlayerHurtingEventArgs ev, StandardDamageHandler damage) =>
        damage is FirearmDamageHandler && ev.Attacker?.CurrentItem is { } weapon
            ? weapon.Type.ToString()
            : damage.GetType().Name.Replace("DamageHandler", string.Empty);

    private float Resistance(string source) =>
        _damageTaken.TryGetValue(source, out float total)
            ? Mathf.Clamp01(total / Mathf.Max(1f, Cfg.DamageToAdapt)) * Mathf.Clamp01(Cfg.MaxResistance)
            : 0f;
}
