using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using ScpExpansion.Items;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>Właściciel SCP-427 po mutacji. Medalion leczy go dalej, aż ciało nie wytrzyma.</summary>
public sealed class Scp427Flesh : CustomScp
{
    private Vector3 _lastPosition;

    public Scp427Flesh(Vector3 position)
    {
        _lastPosition = position;
    }

    private static Scp427Config Cfg => Plugin.Cfg.Scp427;

    public override string DisplayName => "SCP-427-1";

    public override string Intro => "Medalion zmienił cię w bezkształtną masę. Grasz po stronie SCP.\nTwoje ciało wciąż rośnie i w końcu nie wytrzyma.";

    public override RoleTypeId BaseRole => RoleTypeId.Scp0492;

    public override float MaxHealth => Cfg.FleshDeathHealth;

    public override float StartHealth => Mathf.Min(Cfg.MutationHealth, Cfg.FleshDeathHealth);

    public override bool IsScpSide => true;

    public override bool KeepPosition => true;

    public override void OnFrame() => _lastPosition = Player.Position;

    public override void OnSecond()
    {
        Player.Heal(Cfg.Regeneration);
        if (Player.Health >= Cfg.FleshDeathHealth - 0.01f)
            Player.Kill("Ciało nie wytrzymało działania SCP-427");
    }

    /// <summary>Medalion wypada po każdej śmierci, także od kul, oraz po wyjściu gracza z serwera.</summary>
    public override void OnRemoved(bool died)
    {
        if (Round.IsRoundInProgress)
            Scp427Item.Drop(_lastPosition);
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (damage != null)
            damage.Damage = Cfg.FleshDamage;
    }
}
