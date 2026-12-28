using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;

namespace ScpExpansion.Core;

/// <summary>Baza dla grywalnych SCP. Jedna instancja = jedno życie jednego gracza.</summary>
public abstract class CustomScp
{
    private string _notice = string.Empty;
    private float _noticeUntil;

    public Player Player { get; internal set; } = null!;

    /// <summary>False przez krótką chwilę między zmianą roli a pełnym ustawieniem gracza.</summary>
    public bool IsReady { get; internal set; }

    public abstract string DisplayName { get; }

    public abstract string Intro { get; }

    public abstract RoleTypeId BaseRole { get; }

    public abstract float MaxHealth { get; }

    /// <summary>Czy gra po stronie SCP (nie rani SCP i one nie rania jego).</summary>
    public abstract bool IsScpSide { get; }

    public virtual float StartHealth => MaxHealth;

    public virtual bool KeepPosition => false;

    /// <summary>Czy to SCP nie pozwala skończyć rundy, dopóki ma kogo zabić.</summary>
    public virtual bool HoldsRound => false;

    public virtual bool IsVisibleTo(Player observer) => true;

    public virtual bool CanPickUp(Pickup pickup) => false;

    public virtual bool CanDrop(Item item) => false;

    /// <summary>Klawisz przypisany w ustawieniach serwera (sugerowany PPM) albo wyrzucanie trzymanego przedmiotu (domyślnie T).</summary>
    public virtual void OnSecondAbility()
    {
    }

    public virtual void OnDying(PlayerDyingEventArgs ev)
    {
    }

    public virtual void OnSpawned()
    {
    }

    /// <param name="died">True, jeśli powodem była śmierć, a nie np. zmiana roli przez admina.</param>
    public virtual void OnRemoved(bool died)
    {
    }

    /// <summary>Co 0,1 s.</summary>
    public virtual void OnFrame()
    {
    }

    /// <summary>Co 1 s.</summary>
    public virtual void OnSecond()
    {
    }

    /// <summary>Klawisz noclip (domyślnie lewy Alt).</summary>
    public virtual void OnAbility()
    {
    }

    public virtual void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
    }

    public virtual void OnHurting(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
    }

    protected virtual string GetHud() => string.Empty;

    /// <summary>Komunikat, który nie zostanie nadpisany przez HUD.</summary>
    public void Notify(string text, float duration = 3f)
    {
        _notice = text;
        _noticeUntil = Time.time + duration;
        Player.SendHint(Format(), Plugin.Cfg.ShowHud ? 1.3f : duration);
    }

    internal void RefreshHud()
    {
        if (Plugin.Cfg.ShowHud && (Time.time < _noticeUntil || GetHud().Length > 0))
            Player.SendHint(Format(), 1.3f);
    }

    /// <summary>Efekty, których nazwa klasy mogłaby się zmienić, włączamy po nazwie.</summary>
    protected void EnableNamedEffect(string name, byte intensity)
    {
        if (Player.TryGetEffect(name, out StatusEffectBase? effect))
            Player.EnableEffect(effect, intensity);
    }

    protected static string Cooldown(string name, float readyAt, string key = "ALT")
    {
        float left = readyAt - Time.time;
        return left <= 0f
            ? $"<color=#7dff7d>[{key}] {name}</color>"
            : $"<color=#a0a0a0>{name}: {Mathf.CeilToInt(left)} s</color>";
    }

    private string Format()
    {
        string notice = Time.time < _noticeUntil ? _notice : string.Empty;
        string hud = Plugin.Cfg.ShowHud ? GetHud() : string.Empty;
        return $"\n\n\n\n\n<size=24>{notice}</size>\n<size=20>{hud}</size>";
    }
}
