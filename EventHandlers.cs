using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp096Events;
using LabApi.Events.Arguments.Scp173Events;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Items;
using ScpExpansion.Roles;
using ScpExpansion.Systems;

namespace ScpExpansion.Core;

public static class EventHandlers
{
    public static void Register()
    {
        ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        ServerEvents.RoundStarted += ScpManager.OnRoundStarted;
        ServerEvents.RoundEndingConditionsCheck += OnRoundEndCheck;
        ServerEvents.RoundEnding += OnRoundEnding;

        PlayerEvents.ChangedRole += OnChangedRole;
        PlayerEvents.Left += OnLeft;
        PlayerEvents.Hurting += OnHurting;
        PlayerEvents.TogglingNoclip += OnTogglingNoclip;
        PlayerEvents.ValidatedVisibility += OnValidatedVisibility;
        PlayerEvents.SearchingPickup += OnSearchingPickup;
        PlayerEvents.DroppingItem += OnDroppingItem;
        PlayerEvents.InteractingScp330 += OnInteractingScp330;
        PlayerEvents.InteractingDoor += OnInteractingDoor;
        PlayerEvents.Cuffing += OnCuffing;
        PlayerEvents.Escaping += OnEscaping;
        PlayerEvents.EnteringPocketDimension += OnEnteringPocketDimension;
        PlayerEvents.Scp1509Resurrecting += OnScp1509Resurrecting;
        PlayerEvents.UsedItem += OnUsedItem;
        PlayerEvents.UsingItem += OnUsingItem;
        PlayerEvents.SpawningRagdoll += OnSpawningRagdoll;
        PlayerEvents.ChangingItem += OnChangingItem;
        PlayerEvents.PickedUpItem += OnPickedUpItem;
        PlayerEvents.Dying += OnDying;

        Scp914Events.ProcessingInventoryItem += OnScp914ProcessingItem;
        Scp096Events.AddingTarget += OnScp096AddingTarget;
        Scp173Events.AddingObserver += OnScp173AddingObserver;
    }

    public static void Unregister()
    {
        ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
        ServerEvents.RoundStarted -= ScpManager.OnRoundStarted;
        ServerEvents.RoundEndingConditionsCheck -= OnRoundEndCheck;
        ServerEvents.RoundEnding -= OnRoundEnding;

        PlayerEvents.ChangedRole -= OnChangedRole;
        PlayerEvents.Left -= OnLeft;
        PlayerEvents.Hurting -= OnHurting;
        PlayerEvents.TogglingNoclip -= OnTogglingNoclip;
        PlayerEvents.ValidatedVisibility -= OnValidatedVisibility;
        PlayerEvents.SearchingPickup -= OnSearchingPickup;
        PlayerEvents.DroppingItem -= OnDroppingItem;
        PlayerEvents.InteractingScp330 -= OnInteractingScp330;
        PlayerEvents.InteractingDoor -= OnInteractingDoor;
        PlayerEvents.Cuffing -= OnCuffing;
        PlayerEvents.Escaping -= OnEscaping;
        PlayerEvents.EnteringPocketDimension -= OnEnteringPocketDimension;
        PlayerEvents.Scp1509Resurrecting -= OnScp1509Resurrecting;
        PlayerEvents.UsedItem -= OnUsedItem;
        PlayerEvents.UsingItem -= OnUsingItem;
        PlayerEvents.SpawningRagdoll -= OnSpawningRagdoll;
        PlayerEvents.ChangingItem -= OnChangingItem;
        PlayerEvents.PickedUpItem -= OnPickedUpItem;
        PlayerEvents.Dying -= OnDying;

        Scp914Events.ProcessingInventoryItem -= OnScp914ProcessingItem;
        Scp096Events.AddingTarget -= OnScp096AddingTarget;
        Scp173Events.AddingObserver -= OnScp173AddingObserver;
    }

    private static void OnWaitingForPlayers()
    {
        ScpManager.ResetRound();
        ScpManager.Start();
    }

    // Role oparte na Tutorialu nie liczą się w grze do warunków końca rundy.
    private static void OnRoundEndCheck(RoundEndingConditionsCheckEventArgs ev)
    {
        if (ev.CanEnd && (IsRoundHeld() || ScpManager.HasPendingRevive) && AreScpEnemiesAlive())
            ev.CanEnd = false;
    }

    private static void OnRoundEnding(RoundEndingEventArgs ev)
    {
        if (ev.LeadingTeam == RoundSummary.LeadingTeam.Draw && IsRoundHeld() && !AreScpEnemiesAlive())
            ev.LeadingTeam = RoundSummary.LeadingTeam.Anomalies;
    }

    private static bool IsRoundHeld() => ScpManager.All.Any(scp => scp.HoldsRound);

    private static bool AreScpEnemiesAlive() =>
        Player.ReadyList.Any(p => p.Team is Team.FoundationForces or Team.Scientists or Team.ClassD);

    private static void OnChangedRole(PlayerChangedRoleEventArgs ev)
    {
        if (ev.Player == null || ScpManager.IsSpawning(ev.Player))
            return;

        ScpManager.Remove(ev.Player, ev.ChangeReason == RoleChangeReason.Died);

        ScpManager.ClearPlayerState(ev.Player, ev.ChangeReason == RoleChangeReason.Escaped);
    }

    private static void OnLeft(PlayerLeftEventArgs ev)
    {
        if (ev.Player == null)
            return;

        ScpManager.Remove(ev.Player, false);
        ScpManager.CancelRevive(ev.Player);
        ScpManager.ClearPlayerState(ev.Player, false);
    }

    private static void OnHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Player == null)
            return;

        StandardDamageHandler? damage = ev.DamageHandler as StandardDamageHandler;
        CustomScp? victim = ScpManager.Get(ev.Player);

        if (ev.Attacker != null && ev.Attacker != ev.Player)
        {
            CustomScp? attacker = ScpManager.Get(ev.Attacker);
            bool involvesCustom = attacker != null || victim != null;
            if (involvesCustom && ScpManager.IsScpSide(ev.Attacker) && ScpManager.IsScpSide(ev.Player))
            {
                ev.IsAllowed = false;
                return;
            }

            attacker?.OnAttacking(ev, damage);
            if (!ev.IsAllowed)
                return;
        }

        victim?.OnHurting(ev, damage);
    }

    private static void OnTogglingNoclip(PlayerTogglingNoclipEventArgs ev)
    {
        CustomScp? scp = ScpManager.Get(ev.Player);
        if (scp == null)
            return;

        ev.IsAllowed = false;
        if (scp.IsReady)
            scp.OnAbility();
    }

    // Wywoływane bardzo często (każdy obserwator x każdy cel), więc najpierw tanie warunki.
    private static void OnValidatedVisibility(PlayerValidatedVisibilityEventArgs ev)
    {
        if (ev.IsVisible && ScpManager.Get(ev.Target) is { } scp && !scp.IsVisibleTo(ev.Player))
            ev.IsVisible = false;
    }

    private static void OnSearchingPickup(PlayerSearchingPickupEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) is { } scp && !scp.CanPickUp(ev.Pickup))
            ev.IsAllowed = false;
    }

    private static void OnDroppingItem(PlayerDroppingItemEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) is { } scp && !scp.CanDrop(ev.Item))
        {
            ev.IsAllowed = false;
            if (scp.IsReady)
                scp.OnSecondAbility();
        }
        else if (CustomItems.Get(ev.Item) is { } custom)
        {
            custom.OnDropping(ev);
        }
        else if (Scp427Item.IsStuck(ev.Player, ev.Item))
        {
            ev.IsAllowed = false;
            Scp427Item.ShowStuck(ev.Player);
        }
    }

    private static void OnInteractingScp330(PlayerInteractingScp330EventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    // SCP oparte na roli Tutorial nie mają kart, więc bez tego utknęłyby w swojej strefie.
    private static void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
    {
        if (ev.Door is CheckpointDoor { IsLocked: false } && ScpManager.Get(ev.Player) != null)
            ev.CanOpen = true;
    }

    private static void OnCuffing(PlayerCuffingEventArgs ev)
    {
        if (ScpManager.Get(ev.Target) != null || ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnEscaping(PlayerEscapingEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnEnteringPocketDimension(PlayerEnteringPocketDimensionEventArgs ev)
    {
        if (ScpManager.Get(ev.Player)?.IsScpSide == true)
            ev.IsAllowed = false;
    }

    private static void OnScp1509Resurrecting(PlayerScp1509ResurrectingEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnScp096AddingTarget(Scp096AddingTargetEventArgs ev)
    {
        // Pierścień SCP-714 tłumi reakcję na wstrząsające obrazy, więc 096 nie znajduje w noszącym ofiary.
        if (ScpManager.Get(ev.Target)?.IsScpSide == true || CustomItems.Ring.IsWorn(ev.Target))
            ev.IsAllowed = false;
    }

    private static void OnScp173AddingObserver(Scp173AddingObserverEventArgs ev)
    {
        if (ScpManager.Get(ev.Target)?.IsScpSide == true)
            ev.IsAllowed = false;
    }

    private static void OnUsingItem(PlayerUsingItemEventArgs ev) => CustomItems.Get(ev.UsableItem)?.OnUsing(ev);

    private static void OnUsedItem(PlayerUsedItemEventArgs ev)
    {
        if (CustomItems.Get(ev.UsableItem) is { } custom)
        {
            custom.OnUsed(ev);
            return;
        }

        switch (ev.UsableItem.Type)
        {
            case ItemType.Adrenaline:
                FatigueSystem.Reduce(ev.Player, 40f);
                break;
            case ItemType.Medkit:
                InfectionSystem.Reduce(ev.Player, 20f);
                break;
            case ItemType.SCP500:
                FatigueSystem.Clear(ev.Player);
                InfectionSystem.Clear(ev.Player);
                break;
        }
    }

    private static void OnSpawningRagdoll(PlayerSpawningRagdollEventArgs ev)
    {
        if (ev.Player != null && Scp835Jp.TryErase(ev.Player))
            ev.IsAllowed = false;
    }

    private static void OnChangingItem(PlayerChangingItemEventArgs ev)
    {
        CustomItems.Get(ev.NewItem)?.ShowDescription(ev.Player);
        if (!Scp427Item.Is(ev.NewItem))
            return;

        ev.IsAllowed = false;
        Scp427Item.ShowStuck(ev.Player);
    }

    private static void OnPickedUpItem(PlayerPickedUpItemEventArgs ev)
    {
        if (Scp427Item.Is(ev.Item))
            Scp427Item.ShowDescription(ev.Player);
        else
            CustomItems.Get(ev.Item)?.ShowDescription(ev.Player);
    }

    // Śmierć zwalnia medalion, żeby mógł wypaść razem z resztą ekwipunku.
    private static void OnDying(PlayerDyingEventArgs ev)
    {
        if (ev.Player == null)
            return;

        ScpManager.Get(ev.Player)?.OnDying(ev);
        if (!ev.IsAllowed)
            return;

        Scp427Item.Release(ev.Player);
        CustomItems.OnDying(ev.Player);
    }

    private static void OnScp914ProcessingItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        if (Scp427Item.Is(ev.Item) || CustomItems.Get(ev.Item) != null)
            ev.IsAllowed = false;
    }
}
