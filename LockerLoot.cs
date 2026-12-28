using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using Logger = LabApi.Features.Console.Logger;
using Random = UnityEngine.Random;

namespace ScpExpansion.Items;

public static class LockerLoot
{
    // Każdy przedmiot trafia do innego pojemnika.
    private static readonly HashSet<LockerChamber> Used = new();

    public static void Reset() => Used.Clear();

    /// <summary>Wkłada przedmioty do losowych zamkniętych pojemników, które wymagają karty. Najpierw do pustych.</summary>
    public static void Place(ItemType type, int amount, string name, Action<ushort> register)
    {
        List<LockerChamber> chambers = Locker.List
            .Where(locker => locker is not (MicroPedestal or ExperimentalWeaponLocker or RifleRackLocker))
            .SelectMany(locker => locker.Chambers)
            .Where(chamber => chamber.RequiredPermissions != 0 && !chamber.IsOpen && !Used.Contains(chamber))
            .OrderBy(chamber => chamber.IsEmpty ? 0 : 1)
            .ThenBy(_ => Random.value)
            .ToList();

        for (int i = 0; i < amount; i++)
        {
            if (chambers.Count == 0)
            {
                Logger.Warn($"Brak wolnych pojemników na kartę dla {name}.");
                return;
            }

            LockerChamber chamber = chambers[0];
            chambers.RemoveAt(0);
            Used.Add(chamber);

            register(chamber.AddItem(type).Serial);
            Logger.Info($"{name} umieszczono w: {chamber.Locker.Room?.Zone}, pozycja {chamber.Locker.Position}");
        }
    }
}
