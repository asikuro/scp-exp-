using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using MapGeneration;
using ScpExpansion.Core;
using ScpExpansion.Roles;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using Random = UnityEngine.Random;

namespace ScpExpansion.Systems;

/// <summary>Automat do kawy, który nalewa każdy płyn. Stoi na mapie, a zamówienie wpisuje się w konsoli.</summary>
public static class Scp294Machine
{
    private const float UseRange = 3f;

    private static readonly List<Vector3> Machines = new();
    private static readonly Drink[] Menu = CreateMenu();
    private static readonly Dictionary<Player, float> ReadyAt = new();
    private static readonly Dictionary<Player, float> PressedAt = new();
    private static int _served;

    private static Scp294Config Cfg => Plugin.Cfg.Scp294;

    public static void Reset()
    {
        Machines.Clear();
        ReadyAt.Clear();
        PressedAt.Clear();
        _served = 0;
    }

    /// <summary>Szuka wolnego miejsca pod ścianą korytarza LCZ.</summary>
    public static void SpawnRandom()
    {
        int wallMask = LayerMask.GetMask("Default");
        int doorMask = LayerMask.GetMask("Door");

        foreach (Door door in SpawnPoints.CorridorDoors(FacilityZone.LightContainment))
        {
            foreach (int side in new[] { 1, -1 })
            {
                Vector3 origin = door.Position + (door.Transform.forward * (2.2f * side)) + (Vector3.up * 1.2f);
                foreach (Vector3 direction in new[] { door.Transform.right, -door.Transform.right })
                {
                    if (!Physics.Raycast(origin, direction, out RaycastHit wall, 6f, wallMask) || wall.distance < 1.2f)
                        continue;
                    if (Mathf.Abs(wall.normal.y) > 0.1f)
                        continue;

                    Vector3 spot = wall.point + (wall.normal * 0.42f);
                    if (!Physics.Raycast(spot, Vector3.down, out RaycastHit floor, 2f, wallMask) || Physics.CheckSphere(spot, 0.9f, doorMask))
                        continue;

                    Place(floor.point, wall.normal);
                    Logger.Info($"SCP-294 stoi w LCZ, pozycja {floor.point}");
                    return;
                }
            }
        }

        Logger.Warn("Nie znaleziono miejsca dla SCP-294.");
    }

    public static void PlaceInFrontOf(Player player)
    {
        Vector3 forward = player.Camera.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 spot = player.Position + (forward * 1.8f);
        Vector3 feet = Physics.Raycast(spot, Vector3.down, out RaycastHit floor, 3f, LayerMask.GetMask("Default"))
            ? floor.point
            : spot + (Vector3.down * 0.96f);
        Place(feet, forward * -1f);
    }

    /// <summary>Zamówienie z konsoli gracza: .294 nazwa płynu.</summary>
    public static bool TryOrder(Player player, string order, out string response)
    {
        if (!CanDrink(player))
        {
            response = "Teraz nie możesz pić.";
            return false;
        }

        if (!Machines.Any(position => (position - player.Position).sqrMagnitude <= UseRange * UseRange))
        {
            response = "Musisz stać przy SCP-294.";
            return false;
        }

        string normalized = Normalize(order);
        Drink? drink = Menu.FirstOrDefault(d => d.Aliases.Contains(normalized));
        if (drink == null)
        {
            response = "OUT OF RANGE";
            player.SendHint("<color=#ffb040>[ OUT OF RANGE ]</color>", 3f);
            return false;
        }

        return Serve(player, drink, out response);
    }

    private static bool Serve(Player player, Drink drink, out string response)
    {
        if (_served >= Cfg.Uses)
        {
            response = "Automat nie reaguje. Uzupełnia zapasy.";
            player.SendHint(response, 3f);
            return false;
        }

        if (ReadyAt.TryGetValue(player, out float readyAt) && Time.time < readyAt)
        {
            response = $"Najpierw dopij poprzedni napój ({Mathf.CeilToInt(readyAt - Time.time)} s).";
            player.SendHint(response, 2f);
            return false;
        }

        ReadyAt[player] = Time.time + Cfg.PlayerCooldown;
        _served++;
        if (_served >= Cfg.Uses)
            ScpManager.RunLater(Cfg.RestockTime, () => _served = 0);

        response = drink.Message;
        player.SendHint($"<color=#d0a070>{drink.Message}</color>", 5f);
        drink.Effect(player);
        return true;
    }

    private static void Place(Vector3 feet, Vector3 facing)
    {
        Quaternion rotation = Quaternion.LookRotation(facing);
        Vector3 center = feet + (Vector3.up * 0.95f);

        ToyFactory.Fixed(PrimitiveType.Cube, center, rotation, new Vector3(0.9f, 1.9f, 0.7f), new Color(0.28f, 0.22f, 0.18f), true);
        ToyFactory.Fixed(PrimitiveType.Cube, center + (facing * 0.36f) + (Vector3.up * 0.45f), rotation, new Vector3(0.6f, 0.35f, 0.03f), new Color(0.75f, 0.75f, 0.7f), false);
        ToyFactory.Fixed(PrimitiveType.Cube, center + (facing * 0.355f) + (Vector3.down * 0.15f), rotation, new Vector3(0.35f, 0.4f, 0.03f), new Color(0.05f, 0.05f, 0.05f), false);
        ToyFactory.Fixed(PrimitiveType.Cylinder, center + (facing * 0.38f) + (Vector3.down * 0.27f), rotation, new Vector3(0.09f, 0.06f, 0.09f), Color.white, false);
        ToyFactory.Light(center + (facing * 0.8f) + (Vector3.up * 0.5f), new Color(1f, 0.85f, 0.6f), 3f, 1.5f);

        TextToy label = TextToy.Create(center + (facing * 0.38f) + (Vector3.up * 0.75f), Quaternion.LookRotation(facing * -1f), Vector3.one * 0.05f, null, false);
        label.TextFormat = "<b>SCP-294</b>";
        label.Spawn();

        // Nieco większy od obudowy, żeby promień interakcji trafiał w niego pierwszy.
        InteractableToy button = InteractableToy.Create(center, rotation, new Vector3(1.05f, 2f, 0.9f), null, false);
        button.InteractionDuration = 0f;
        button.OnInteracted += OnInteracted;
        button.Spawn();

        Machines.Add(center);
    }

    private static void OnInteracted(Player player)
    {
        if (!CanDrink(player))
            return;

        // Pierwsze naciśnięcie pokazuje instrukcję, drugie zamawia napój losowy.
        if (!PressedAt.TryGetValue(player, out float pressedAt) || Time.time - pressedAt > 6f)
        {
            PressedAt[player] = Time.time;
            player.SendHint("<b>SCP-294</b>\nWpisz w konsoli (~): <b>.294 nazwa płynu</b>, np. .294 kawa\nNaciśnij jeszcze raz, aby dostać coś losowego.", 6f);
            return;
        }

        PressedAt.Remove(player);
        Serve(player, Menu[Random.Range(0, Menu.Length)], out _);
    }

    private static bool CanDrink(Player player) =>
        player.IsAlive && (ScpManager.IsHumanTarget(player) || ScpManager.Get(player) is Scp073);

    private static string Normalize(string text)
    {
        StringBuilder builder = new();
        foreach (char c in text.Trim().ToLowerInvariant().Replace('ł', 'l').Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return builder.ToString();
    }

    // Aliasy zapisujemy małymi literami i bez polskich znaków.
    private static Drink[] CreateMenu() => new[]
    {
        new Drink("Gorąca, mocna kawa. Od razu się budzisz.", p =>
        {
            FatigueSystem.Reduce(p, 50f);
            p.StaminaRemaining = 1f;
            p.ApplyEffect<MovementBoost>(10, 20f);
        }, "kawa", "coffee", "espresso", "czarna kawa"),
        new Drink("Herbata. Uspokaja.", p =>
        {
            FatigueSystem.Reduce(p, 25f);
            p.AddRegeneration(1f, 20f);
        }, "herbata", "tea"),
        new Drink("Zwykła, zimna woda. Gasi oparzenia.", p =>
        {
            p.DisableEffect<Burned>();
            p.Heal(10f);
        }, "woda", "water"),
        new Drink("Kubek jest pełen twojej własnej krwi. Osuwasz się na ziemię.", p =>
        {
            p.EnableEffect<Concussed>(1, 15f);
            p.Damage(60f, "Zamówił kubek Joego w SCP-294");
        }, "joe", "kubek joe", "kubek joego", "cup of joe", "krew", "blood"),
        new Drink("Cola o dziwnie znajomym smaku. Serce wali jak młot.", p => p.EnableEffect<Scp207>(1), "cola", "coca-cola", "scp-207"),
        new Drink("Mocne. Bardzo mocne.", p =>
        {
            p.CreateAhpProcess(30f, 75f, 1f, 0.7f, 0f, false);
            p.ApplyEffect<Concussed>(1, 15f);
        }, "wodka", "vodka", "piwo", "beer", "wino", "alkohol", "whisky", "bimber"),
        new Drink("Wylewasz kwas na siebie. To był zły pomysł.", p =>
        {
            p.EnableEffect<Burned>(1, 15f);
            p.Damage(70f, "Wypił kwas z SCP-294");
        }, "kwas", "acid", "kwas solny", "kwas siarkowy", "lawa", "lava", "magma"),
        new Drink("Smakuje chemią. Żołądek skręca się w supeł.", p => p.EnableEffect<Poisoned>(1, 25f), "trucizna", "poison", "benzyna", "rtec", "wybielacz", "cyjanek"),
        new Drink("Ciekły azot. Kończyny drętwieją.", p =>
        {
            p.EnableEffect<Slowness>(50, 12f);
            p.Damage(35f, "Wypił ciekły azot z SCP-294");
        }, "ciekly azot", "azot", "liquid nitrogen"),
        new Drink("Czarny płyn. Przypominasz sobie całe swoje życie.", p =>
        {
            FatigueSystem.Clear(p);
            p.Heal(40f);
        }, "historia mojego zycia", "moja historia", "my life story"),
        new Drink("Najlepszy napój, jaki kiedykolwiek piłeś. Prawie się wzruszasz.", p =>
        {
            p.Heal(75f);
            p.CreateAhpProcess(25f, 75f, 0.5f, 0.7f, 0f, false);
        }, "najlepszy napoj", "najlepszy napoj jaki pilem", "best drink"),
        new Drink("Lawendowy płyn. Jest tak doskonały, że doznajesz szoku.", p =>
        {
            p.EnableEffect<Blindness>(255, 6f);
            p.EnableEffect<Ensnared>(1, 6f);
        }, "idealny napoj", "doskonaly napoj", "perfect drink", "the perfect drink"),
        new Drink("Nagle wiesz, jak opatrywać rany. Leczysz wszystkich wokół.", p =>
        {
            foreach (Player other in Player.ReadyList.Where(o => ScpManager.IsHumanTarget(o) && o.IsWithin(p, 6f)).ToArray())
                other.Heal(40f);
        }, "wiedza medyczna", "medical knowledge"),
        new Drink("Prawie wrząca woda chlapie ci na ręce.", p =>
        {
            p.EnableEffect<Burned>(1, 8f);
            p.Damage(10f, "Poparzony przez SCP-294");
        }, "wrzatek", "zaskocz mnie", "surprise me", "niespodzianka"),
    };

    private sealed class Drink(string message, Action<Player> effect, params string[] aliases)
    {
        public string Message { get; } = message;

        public Action<Player> Effect { get; } = effect;

        public string[] Aliases { get; } = aliases;
    }
}
