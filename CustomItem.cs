using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;

namespace ScpExpansion.Items;

/// <summary>Baza dla przedmiotów SCP. Rozpoznajemy je po numerze seryjnym, więc zwykłe egzemplarze działają normalnie.</summary>
public abstract class CustomItem
{
    private readonly HashSet<ushort> _serials = new();

    public abstract string Id { get; }

    public abstract string Description { get; }

    protected abstract ItemType BaseItem { get; }

    protected abstract int Amount { get; }

    public bool Is(Item item) => _serials.Contains(item.Serial);

    public bool Give(Player player)
    {
        if (player.IsInventoryFull || player.AddItem(BaseItem) is not { } item)
            return false;

        _serials.Add(item.Serial);
        OnRegistered();
        ShowDescription(player);
        return true;
    }

    public void SpawnInLockers() => LockerLoot.Place(BaseItem, Amount, $"SCP-{Id}", serial =>
    {
        _serials.Add(serial);
        OnRegistered();
    });

    public void ShowDescription(Player player) => player.SendHint($"<color=#9fe8ff><b>SCP-{Id.ToUpperInvariant()}</b></color>\n{Description}", 5f);

    /// <summary>Pojawił się nowy egzemplarz.</summary>
    protected virtual void OnRegistered()
    {
    }

    public virtual void OnUsing(PlayerUsingItemEventArgs ev)
    {
    }

    public virtual void OnUsed(PlayerUsedItemEventArgs ev)
    {
    }

    public virtual void OnDropping(PlayerDroppingItemEventArgs ev)
    {
    }

    public virtual void OnDying(Player player)
    {
    }

    public virtual void OnFrame()
    {
    }

    public virtual void OnSecond()
    {
    }

    public virtual void ClearPlayer(Player player)
    {
    }

    public virtual void Reset() => _serials.Clear();
}
