using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using ScpExpansion.Roles;
using ScpExpansion.Systems;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace ScpExpansion.Items;

/// <summary>Medalion, którego nie da się pozbyć: działa z ekwipunku i stale dodaje zdrowie, aż właściciel zmutuje.</summary>
public static class Scp427Item
{
    private const string StuckHint = "<color=#9fe8ff>SCP-427 nie daje się zdjąć.</color>";

    private const string Description =
        "<color=#9fe8ff><b>SCP-427</b></color>\nMedalion zaciska się na twojej szyi. Nie zdejmiesz go.\nStale dodaje ci zdrowia, także ponad normę. Do czasu.";

    private static readonly HashSet<ushort> Serials = new();
    private static readonly Dictionary<Player, float> OriginalMaxHealth = new();
    private static readonly HashSet<Player> Released = new();
    private static readonly HashSet<Player> Warned = new();
    private static readonly Dictionary<Player, float> StuckHintAt = new();
    private static readonly Dictionary<ushort, LocketMarker> Markers = new();
    private static readonly Dictionary<Player, LightSourceToy> Glows = new();

    private static Scp427Config Cfg => Plugin.Cfg.Scp427;

    private static ItemType BaseItem
    {
        get
        {
            if (Cfg.BaseItem is ItemType.Lantern or ItemType.Flashlight)
                return Cfg.BaseItem;

            Logger.Warn($"scp427.base_item: {Cfg.BaseItem} jest niedozwolony. Używam Lantern.");
            return ItemType.Lantern;
        }
    }

    public static bool Is(Item? item) => item is LightItem && Serials.Contains(item.Serial);

    /// <summary>Medalion trzyma się żywego właściciela; puszcza dopiero przy śmierci lub mutacji.</summary>
    public static bool IsStuck(Player player, Item? item) => Is(item) && !Released.Contains(player);

    public static void Release(Player player) => Released.Add(player);

    public static bool Give(Player player)
    {
        if (player.IsInventoryFull || player.AddItem(BaseItem) is not { } item)
            return false;

        Serials.Add(item.Serial);
        ShowDescription(player);
        return true;
    }

    public static void ShowDescription(Player player) => ShowPicture(player, Scp427Pictures.Worn, Description, 7f);

    /// <summary>Próba wyjęcia lub wyrzucenia medalionu. Obrazek jest duży, więc nie wysyłamy go przy każdym kliknięciu.</summary>
    public static void ShowStuck(Player player)
    {
        if (StuckHintAt.TryGetValue(player, out float shownAt) && Time.time - shownAt < 3f)
            return;

        StuckHintAt[player] = Time.time;
        ShowPicture(player, Scp427Pictures.Closed, StuckHint, 3f);
    }

    public static void SpawnInLockers(int amount)
    {
        ItemType type = BaseItem;
        LockerLoot.Place(type, amount, "SCP-427", serial => Serials.Add(serial));
    }

    /// <summary>Kładzie medalion na ziemi, np. po śmierci SCP-427-1.</summary>
    public static void Drop(Vector3 position)
    {
        if (Pickup.Create(BaseItem, position) is { } pickup)
            Serials.Add(pickup.Serial);
    }

    /// <summary>Model 3D nad leżącymi medalionami i poświata noszących.</summary>
    public static void OnFrame()
    {
        foreach (ushort serial in Serials)
        {
            Pickup? pickup = Cfg.GroundMarker ? Pickup.Get(serial) : null;
            if (pickup is { IsDestroyed: false, IsSpawned: true })
            {
                if (!Markers.TryGetValue(serial, out LocketMarker marker))
                    Markers[serial] = marker = new LocketMarker();
                marker.Move(pickup.Position);
            }
            else
            {
                RemoveMarker(serial);
            }
        }

        if (!Cfg.Glow)
            return;

        foreach (Player player in OriginalMaxHealth.Keys)
        {
            if (player.IsDestroyed)
                continue;

            Vector3 position = player.Position + (Vector3.up * 0.22f);
            if (Glows.TryGetValue(player, out LightSourceToy glow) && !glow.IsDestroyed)
                glow.Position = position;
            else
                Glows[player] = ToyFactory.Light(position, new Color(0.08f, 1f, 0.77f), 2.7f, 1.35f);
        }
    }

    public static void OnSecond()
    {
        if (Serials.Count == 0 && OriginalMaxHealth.Count == 0)
            return;

        foreach (Player player in Player.ReadyList.ToArray())
        {
            if (!player.IsAlive)
                continue;

            Item? locket = player.Items.FirstOrDefault(Is);
            if (locket != null)
                Regenerate(player, locket);
            else
                RestoreMaxHealth(player);
        }
    }

    /// <summary>Wywoływane po zmianie roli, gdy gra sama ustawiła już nowe maksymalne zdrowie.</summary>
    public static void ClearPlayer(Player player)
    {
        OriginalMaxHealth.Remove(player);
        Released.Remove(player);
        Warned.Remove(player);
        StuckHintAt.Remove(player);
        RemoveGlow(player);
    }

    public static void Reset()
    {
        foreach (ushort serial in Markers.Keys.ToArray())
            RemoveMarker(serial);
        foreach (Player player in Glows.Keys.ToArray())
            RemoveGlow(player);

        StuckHintAt.Clear();
        Serials.Clear();
        OriginalMaxHealth.Clear();
        Released.Clear();
        Warned.Clear();
    }

    private static void ShowPicture(Player player, string picture, string text, float duration)
    {
        string content = Cfg.ShowPictures
            ? $"<size={Cfg.PictureSize}><line-height={Cfg.PictureLineHeight}%>{picture}</line-height></size>\n{text}"
            : text;
        player.SendHint(content, duration);
    }

    private static void RemoveMarker(ushort serial)
    {
        if (!Markers.TryGetValue(serial, out LocketMarker marker))
            return;

        Markers.Remove(serial);
        marker.Destroy();
    }

    private static void RemoveGlow(Player player)
    {
        if (!Glows.TryGetValue(player, out LightSourceToy glow))
            return;

        Glows.Remove(player);
        ToyFactory.Remove(glow);
    }

    private static void Regenerate(Player player, Item locket)
    {
        if (!OriginalMaxHealth.ContainsKey(player))
        {
            OriginalMaxHealth[player] = player.MaxHealth;
            player.MaxHealth = Mathf.Max(player.MaxHealth, Cfg.MutationHealth);
        }

        player.Heal(Cfg.Regeneration);
        player.DisableEffect<Poisoned>();
        player.DisableEffect<Bleeding>();
        player.DisableEffect<Hemorrhage>();
        player.DisableEffect<Burned>();
        FatigueSystem.Reduce(player, 2f);
        InfectionSystem.Reduce(player, 3f);

        if (player.Health >= Cfg.MutationHealth - 0.01f)
            Mutate(player, locket);
        else if (player.Health >= Cfg.MutationHealth * 0.85f && Warned.Add(player))
            ShowPicture(player, Scp427Pictures.Open, "<color=#ff3030><b>Twoja skóra zaczyna się przelewać...</b></color>", 5f);
    }

    /// <summary>Gdy gracz straci medalion (np. po skuciu), wraca do zwykłego limitu zdrowia.</summary>
    private static void RestoreMaxHealth(Player player)
    {
        if (!OriginalMaxHealth.TryGetValue(player, out float original))
            return;

        OriginalMaxHealth.Remove(player);
        Warned.Remove(player);
        RemoveGlow(player);
        player.MaxHealth = original;
        player.Health = Mathf.Min(player.Health, original);
    }

    private static void Mutate(Player player, Item locket)
    {
        Vector3 position = player.Position;

        // Medalion wrasta w ciało: znika z ekwipunku i wypadnie dopiero po śmierci SCP-427-1.
        Serials.Remove(locket.Serial);
        RemoveMarker(locket.Serial);
        player.RemoveItem(locket);
        Release(player);
        player.DropEverything();
        ScpManager.Spawn(player, new Scp427Flesh(position), position);
    }
}
