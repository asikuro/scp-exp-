using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>
/// Drogówka z zaświatów. Przyspiesza, gdy ktoś biegnie, i ładuje wtedy pasek.
/// Pełny pasek zatrzymuje biegnącego (Alt) albo, gdy nikt już nie biegnie, sam przenosi za plecy ofiary.
/// </summary>
public sealed class Scp973 : CustomScp
{
    private LightSourceToy? _siren;
    private Player? _prey;
    private bool _boosted;
    private float _boostUntil;
    private float _preyUntil;
    private float _threshold;
    private float _bar;

    private static Scp973Config Cfg => Plugin.Cfg.Scp973;

    public override string DisplayName => "SCP-973-2";

    public override string Intro => "Przyspieszasz, gdy ktoś biegnie, i ładujesz pasek. Dotknij ofiary, aby ją ranić.\nPełny pasek: [ALT] zatrzymuje biegnącego, a gdy wszyscy staną, pojawiasz się za ofiarą.";

    public override RoleTypeId BaseRole => RoleTypeId.Tutorial;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    public override bool HoldsRound => true;

    private bool IsBarFull => _bar >= 1f;

    public override void OnSpawned() => RollThreshold();

    public override void OnRemoved(bool died) => RemoveSiren();

    public override void OnFrame()
    {
        if (_siren is not { IsDestroyed: false })
            return;

        _siren.Position = Player.Position + (Vector3.up * 1.2f);
        _siren.Color = Time.time % 0.8f < 0.4f ? Color.red : Color.blue;
    }

    public override void OnSecond()
    {
        Player? runner = FindRunner();
        if (runner != null)
        {
            if (runner != _prey)
                runner.SendHint("<color=#ff3030><b>Uciekaj, ██████.</b></color>", 4f);

            SetPrey(runner);

            // Krótki zapas, żeby prędkość nie skakała, gdy cel zwolni na moment.
            _boostUntil = Time.time + 1.5f;
        }

        SetBoost(Time.time < _boostUntil);
        if (_boosted)
            _bar = Mathf.Min(1f, _bar + (1f / Mathf.Max(1f, Cfg.BarFillTime)));
        else if (IsBarFull)
            AppearBehindVictim();

        StrikePrey();
    }

    public override void OnAbility()
    {
        if (!IsBarFull)
        {
            Notify("Pasek nie jest jeszcze pełny.");
            return;
        }

        if (!_boosted || !IsValidPrey())
        {
            Notify("Nikt nie biegnie.");
            return;
        }

        _bar = 0f;
        _preyUntil = Time.time + Cfg.PreyWindow;
        _prey!.EnableEffect<Ensnared>(1, Cfg.StopDuration);
        _prey.SendHint("<color=#ff3030><b>ZATRZYMAJ SIĘ.</b></color>", Cfg.StopDuration);
        Notify($"<color=#ff5050>Zatrzymano: {_prey.DisplayName}</color>");
    }

    // Zwykłe ciosy nie istnieją: jedyną bronią jest dogonienie ofiary.
    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage) => ev.IsAllowed = false;

    protected override string GetHud()
    {
        int filled = Mathf.RoundToInt(_bar * 10f);
        string color = IsBarFull ? "#ff3030" : "#ffb060";
        string bar = $"<color={color}>{new string('█', filled)}</color><color=#505050>{new string('█', 10 - filled)}</color>";
        string state = IsBarFull && _boosted ? "<color=#7dff7d>[ALT] Zatrzymaj</color>"
            : _boosted ? "<color=#ff5050>POŚCIG</color>"
            : "<color=#a0a0a0>Czekasz na biegnących</color>";
        return $"{bar}   {state}";
    }

    private void AppearBehindVictim()
    {
        // Bez pokoju jest m.in. gracz w masce SCP-1499, za którym nie da się pojawić.
        Player? victim = IsValidPrey() && _prey!.Room != null ? _prey : Player.ReadyList
            .Where(p => ScpManager.IsHumanTarget(p) && p.Room != null)
            .OrderBy(p => (p.Position - Player.Position).sqrMagnitude)
            .FirstOrDefault();
        if (victim == null)
            return;

        _bar = 0f;
        SetPrey(victim);
        Player.Position = SpawnPoints.Behind(victim, 2.2f);
        victim.SendHint("<color=#ff3030>Syrena. Tuż za tobą.</color>", 3f);
        Notify($"<color=#ff5050>Pojawiasz się za: {victim.DisplayName}</color>");
    }

    private void StrikePrey()
    {
        if (IsValidPrey() && Time.time < _preyUntil && _prey!.IsWithin(Player, 2f) && Player.HasLineOfSight(_prey))
            _prey.Damage(Cfg.ContactDamage, "Dogoniony przez SCP-973");
    }

    private bool IsValidPrey() => _prey is { IsDestroyed: false } && ScpManager.IsHumanTarget(_prey);

    private void SetPrey(Player prey)
    {
        _prey = prey;
        _preyUntil = Time.time + Cfg.PreyWindow;
    }

    private void SetBoost(bool active)
    {
        if (active == _boosted)
            return;

        _boosted = active;
        if (active)
        {
            _siren = ToyFactory.Light(Player.Position, Color.red, 9f, 6f);
            Player.EnableEffect<MovementBoost>(Cfg.SpeedBoost);
            return;
        }

        Player.DisableEffect<MovementBoost>();
        RemoveSiren();
        RollThreshold();
    }

    private void RollThreshold() => _threshold = Random.Range(Cfg.MinThreshold, Cfg.MaxThreshold);

    private Player? FindRunner() => Player.ReadyList
        .Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.DetectRange)
            && Mathf.Abs(p.Position.y - Player.Position.y) < 6f && HorizontalSpeed(p) > _threshold)
        .OrderBy(p => (p.Position - Player.Position).sqrMagnitude)
        .FirstOrDefault();

    private static float HorizontalSpeed(Player player)
    {
        Vector3 velocity = player.Velocity;
        return new Vector2(velocity.x, velocity.z).magnitude;
    }

    private void RemoveSiren()
    {
        ToyFactory.Remove(_siren);
        _siren = null;
    }
}
