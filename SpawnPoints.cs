using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using UnityEngine;

namespace ScpExpansion.Core;

public static class SpawnPoints
{
    /// <summary>
    /// Punkt tuż obok drzwi zwykłego korytarza. Przy drzwiach zawsze jest podłoga,
    /// a pominięcie pokoi nazwanych omija m.in. bramy Tesli i przechowalnie.
    /// </summary>
    public static Vector3? Random(FacilityZone zone)
    {
        Door? door = CorridorDoors(zone).FirstOrDefault();
        return door == null ? null : door.Position + (door.Transform.forward * 1.3f) + Vector3.up;
    }

    /// <summary>Drzwi zwykłych korytarzy strefy w losowej kolejności.</summary>
    public static Door[] CorridorDoors(FacilityZone zone) => Room.Get(zone)
        .Where(room => room.Name == default(RoomName))
        .SelectMany(room => room.Doors)
        .Where(door => door is not ElevatorDoor && !door.IsLocked)
        .Distinct()
        .OrderBy(_ => UnityEngine.Random.value)
        .ToArray();

    /// <summary>Miejsce za plecami gracza albo jego własna pozycja, jeśli za nim jest ściana lub przepaść.</summary>
    public static Vector3 Behind(Player player, float distance)
    {
        Vector3 back = player.Camera.forward * -1f;
        back.y = 0f;
        Vector3 candidate = player.Position + (back.normalized * distance);
        int mask = LayerMask.GetMask("Default", "Door", "Glass");

        bool blocked = Physics.Linecast(player.Position, candidate, mask)
            || !Physics.Raycast(candidate, Vector3.down, 2f, mask);
        return blocked ? player.Position : candidate;
    }
}
