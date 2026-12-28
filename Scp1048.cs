using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using ScpExpansion.Systems;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>„Miś Budowniczy”: atakuje wszystkich ludzi, a z ciał graczy tworzy słabsze kopie, którymi ci gracze dalej grają.</summary>
public sealed class Scp1048 : CustomScp
{
    private static readonly Color[] Colors =
    {
        new(0.55f, 0.35f, 0.18f),
        new(0.85f, 0.6f, 0.52f),
        new(0.33f, 0.2f, 0.12f),
        new(0.5f, 0.24f, 0.1f),
    };

    /// <summary>0 = oryginał, 1 = 1048-A, 2 = 1048-B i tak dalej.</summary>
    private readonly int _copyNumber;
    private BearModel? _model;
    private float _copyReadyAt;

    public Scp1048()
    {
    }

    private Scp1048(int copyNumber)
    {
        _copyNumber = copyNumber;
    }

    private static Scp1048Config Cfg => Plugin.Cfg.Scp1048;

    public override string DisplayName => IsCopy ? $"SCP-1048-{(char)('A' + _copyNumber - 1)}" : "SCP-1048";

    public override string Intro => IsCopy
        ? "SCP-1048 zbudował cię z twojego własnego ciała.\nGrasz po stronie SCP."
        : "Wyglądasz uroczo, ale grasz po stronie SCP i atakujesz ludzi.\n[ALT] przy ciele gracza: zrób z niego swoją kopię.";

    public override RoleTypeId BaseRole => RoleTypeId.Tutorial;

    public override float MaxHealth => Cfg.MaxHealth * Stats;

    public override bool IsScpSide => true;

    public override bool HoldsRound => true;

    private bool IsCopy => _copyNumber > 0;

    private float Stats => IsCopy ? Cfg.CopyStats : 1f;

    private Vector3 Feet => Player.Position + (Vector3.down * (0.96f * Cfg.ModelScale));

    public override void OnSpawned()
    {
        Player.Scale = Vector3.one * Cfg.ModelScale;
        EnableNamedEffect("Fade", 255);
        _model = new BearModel(Colors[_copyNumber % Colors.Length], 1.3f);
        OnFrame();

        if (Player.AddItem(ItemType.SCP1509) is Scp1509Item blade)
        {
            blade.EquippedHS = 0f;
            Player.CurrentItem = blade;
        }
    }

    public override void OnRemoved(bool died)
    {
        _model?.Destroy();
        _model = null;
    }

    public override void OnFrame() => _model?.Place(Feet, Player.Camera.forward);

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (damage != null)
            damage.Damage = Cfg.Damage * Stats;
    }

    public override void OnAbility()
    {
        if (IsCopy || Time.time < _copyReadyAt)
            return;

        int number = FreeCopyNumber();
        if (number == 0)
        {
            Notify("Masz już tyle kopii, ile możesz.");
            return;
        }

        Ragdoll? body = Ragdoll.List
            .Where(r => !r.IsDestroyed && (r.Position - Player.Position).sqrMagnitude < 2.5f * 2.5f)
            .OrderBy(r => (r.Position - Player.Position).sqrMagnitude)
            .FirstOrDefault();
        if (body == null)
        {
            Notify("Podejdź do ciała gracza.");
            return;
        }

        if (FindSoul(body) is not { } soul)
        {
            Notify("Nikt nie może zagrać tą kopią.");
            return;
        }

        body.Destroy();
        _copyReadyAt = Time.time + Cfg.CopyCooldown;
        Scp1048 copy = new(number);
        ScpManager.Spawn(soul, copy, Player.Position + (Vector3.up * 0.7f));
        Notify($"Powstaje {copy.DisplayName}: {soul.DisplayName}");
    }

    protected override string GetHud() => IsCopy
        ? "<color=#a0a0a0>Kopia SCP-1048</color>"
        : $"{Cooldown("Stwórz kopię z ciała", _copyReadyAt)}   Kopie: {CopyCount()}/{Cfg.CopyLimit}";

    private static int CopyCount() => ScpManager.All.Count(scp => scp is Scp1048 { IsCopy: true });

    /// <returns>Najniższy wolny numer kopii albo 0, gdy limit jest wyczerpany.</returns>
    private static int FreeCopyNumber() => Enumerable.Range(1, Mathf.Max(0, Cfg.CopyLimit))
        .FirstOrDefault(number => !ScpManager.All.Any(scp => scp is Scp1048 bear && bear._copyNumber == number));

    /// <summary>Właściciel ciała, a jeśli już gra albo wyszedł, to losowy obserwator.</summary>
    private static Player? FindSoul(Ragdoll body)
    {
        Player? owner = Player.Get(body.Base.Info.OwnerHub);
        if (owner is { IsDestroyed: false, Role: RoleTypeId.Spectator })
            return owner;

        return Player.ReadyList
            .Where(p => p.Role == RoleTypeId.Spectator)
            .OrderBy(_ => Random.value)
            .FirstOrDefault();
    }
}
