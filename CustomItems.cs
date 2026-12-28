using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;

namespace ScpExpansion.Items;

/// <summary>Rejestr przedmiotów SCP. SCP-427 ma osobną klasę, bo działa bez użycia.</summary>
public static class CustomItems
{
    public static readonly Scp714 Ring = new();

    public static readonly IReadOnlyList<CustomItem> All = new CustomItem[] { Ring, new Scp1499(), new Scp420J() };

    public static CustomItem? Get(Item? item) => item == null ? null : All.FirstOrDefault(custom => custom.Is(item));

    public static CustomItem? Find(string id) => All.FirstOrDefault(custom => custom.Id == id.ToLowerInvariant());

    public static void SpawnAll()
    {
        foreach (CustomItem item in All)
            item.SpawnInLockers();
    }

    public static void OnFrame()
    {
        foreach (CustomItem item in All)
            item.OnFrame();
    }

    public static void OnSecond()
    {
        foreach (CustomItem item in All)
            item.OnSecond();
    }

    public static void OnDying(Player player)
    {
        foreach (CustomItem item in All)
            item.OnDying(player);
    }

    public static void ClearPlayer(Player player)
    {
        foreach (CustomItem item in All)
            item.ClearPlayer(player);
    }

    public static void Reset()
    {
        foreach (CustomItem item in All)
            item.Reset();
    }
}
