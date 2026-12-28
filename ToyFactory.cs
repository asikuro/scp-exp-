using LabApi.Features.Wrappers;
using UnityEngine;
using PrimitiveFlags = AdminToys.PrimitiveFlags;

namespace ScpExpansion.Core;

public static class ToyFactory
{
    /// <summary>Bryła ruchoma: płynnie śledzona przez klientów, bez kolizji.</summary>
    public static PrimitiveObjectToy Moving(PrimitiveType type, Vector3 position, Vector3 scale, Color color)
    {
        PrimitiveObjectToy toy = Create(type, position, Quaternion.identity, scale, color, PrimitiveFlags.Visible);
        toy.MovementSmoothing = 60;
        toy.SyncInterval = 0.05f;
        toy.Spawn();
        return toy;
    }

    public static PrimitiveObjectToy Fixed(PrimitiveType type, Vector3 position, Quaternion rotation, Vector3 scale, Color color, bool collidable)
    {
        PrimitiveFlags flags = collidable ? PrimitiveFlags.Visible | PrimitiveFlags.Collidable : PrimitiveFlags.Visible;
        PrimitiveObjectToy toy = Create(type, position, rotation, scale, color, flags);
        toy.Spawn();
        return toy;
    }

    public static LightSourceToy Light(Vector3 position, Color color, float range, float intensity)
    {
        LightSourceToy light = LightSourceToy.Create(position);
        light.Color = color;
        light.Range = range;
        light.Intensity = intensity;
        light.MovementSmoothing = 60;
        return light;
    }

    public static void Remove(AdminToy? toy)
    {
        if (toy is { IsDestroyed: false })
            toy.Destroy();
    }

    private static PrimitiveObjectToy Create(PrimitiveType type, Vector3 position, Quaternion rotation, Vector3 scale, Color color, PrimitiveFlags flags)
    {
        PrimitiveObjectToy toy = PrimitiveObjectToy.Create(position, rotation, scale, null, false);
        toy.Type = type;
        toy.Color = color;
        toy.Flags = flags;
        return toy;
    }
}
