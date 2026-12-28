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

/// <summary>Niewidzialny łowca, który wycieńcza wszystkich ludzi w pobliżu.</summary>
public sealed class Scp966 : CustomScp
{
    private float _waveReadyAt;
    private int _auraTargets;
    private ScpModel? _model;

    private static Scp966Config Cfg => Plugin.Cfg.Scp966;

    public override string DisplayName => "SCP-966";

    public override string Intro => "Ludzie widzą cię tylko w goglach SCP-1344. Sama twoja obecność powoli ich zabija i odbiera im siły.\nTrzymaj się blisko ofiar. [ALT] fala bezsenności.";

    public override RoleTypeId BaseRole => RoleTypeId.Scp0492;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    // Środek gracza jest ok. 0,96 m nad podłogą.
    private Vector3 Feet => Player.Position + (Vector3.down * 0.96f);

    public override void OnSpawned()
    {
        EnableNamedEffect("SilentWalk", 10);
        _model = Cfg.UseModel ? ScpModel.Create(Scp966Model.Spec, Feet) : null;
        if (_model == null)
            return;

        OnFrame();

        // Chowa postać zombie, w której miejscu stoi teraz model.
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
            _model.Update(Feet, Player.LookRotation.y, _auraTargets > 0, CanSeeModel);
        }
        catch (System.Exception ex)
        {
            // Lepiej stracić model, niż zostawić go widocznego dla wszystkich.
            Logger.Error(ex);
            _model.Destroy();
            _model = null;
        }
    }

    /// <summary>Widzą go tylko SCP, obserwatorzy i ludzie w goglach SCP-1344. Atak, rany i odległość niczego nie zmieniają.</summary>
    public override bool IsVisibleTo(Player observer)
    {
        if (!observer.IsAlive || ScpManager.IsScpSide(observer))
            return true;

        return observer.HasEffect<Scp1344>();
    }

    public override void OnSecond()
    {
        Player[] targets = Player.ReadyList
            .Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.AuraRange) && Player.HasLineOfSight(p))
            .ToArray();

        _auraTargets = targets.Length;
        foreach (Player target in targets)
        {
            float damage = Mathf.Lerp(Cfg.AuraMinDamage, Cfg.AuraMaxDamage, FatigueSystem.Get(target) / 100f);
            FatigueSystem.Add(target, Cfg.AuraFatigue);
            target.StaminaRemaining = Mathf.Max(0f, target.StaminaRemaining - Cfg.AuraStaminaDrain);

            // Celowo bez atakującego: OnAttacking blokuje wszystkie zwykłe ciosy tej roli.
            target.Damage(damage, "Śmierć z wycieńczenia. SCP-966 był tuż obok");
        }
    }

    public override void OnAbility()
    {
        if (Time.time < _waveReadyAt)
            return;

        Player[] targets = Player.ReadyList
            .Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.WaveRange))
            .ToArray();

        if (targets.Length == 0)
        {
            Notify("Nikogo nie ma w zasięgu fali.");
            return;
        }

        _waveReadyAt = Time.time + Cfg.WaveCooldown;
        foreach (Player target in targets)
        {
            bool shielded = target.Items.Any(item => item.Type == ItemType.ArmorHeavy);
            FatigueSystem.Add(target, shielded ? Cfg.WaveFatigue * 0.5f : Cfg.WaveFatigue);
        }

        _model?.Play(ModelMove.Special);
        Notify($"<color=#c9a0ff>Fala trafiła. Ofiary: {targets.Length}</color>");
    }

    /// <summary>Cios zombie (LPM) nie zadaje obrażeń.</summary>
    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage) => ev.IsAllowed = false;

    // Sam gracz i ktoś, kto patrzy jego oczami, mieliby model na twarzy.
    private bool CanSeeModel(Player observer) =>
        observer != Player && observer.CurrentlySpectating != Player && IsVisibleTo(observer);

    protected override string GetHud()
    {
        string aura = _auraTargets > 0
            ? $"<color=#ff5050>Aura rani: {_auraTargets}</color>"
            : "<color=#a0a0a0>Nikogo w zasięgu aury</color>";
        return $"{aura}   {Cooldown("Fala bezsenności", _waveReadyAt)}";
    }
}
