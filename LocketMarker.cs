using System.Collections.Generic;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using UnityEngine;
using PrimitiveFlags = AdminToys.PrimitiveFlags;

namespace ScpExpansion.Systems;

/// <summary>Model 3D medalionu SCP-427 z 18 brył, przeniesiony z pluginu Locket427. Unosi się nad leżącym przedmiotem.</summary>
public sealed class LocketMarker
{
    private static readonly Color Silver = new(0.78f, 0.84f, 0.93f);
    private static readonly Color Inside = new(0.065f, 0.10f, 0.14f);

    private readonly List<(PrimitiveObjectToy Toy, Vector3 Offset)> _parts = new();
    private Vector3 _origin;

    public void Move(Vector3 position)
    {
        Vector3 center = position + (Vector3.up * 0.23f);
        if (_parts.Count == 0)
        {
            _origin = center;
            Build();
            return;
        }

        if ((_origin - center).sqrMagnitude < 0.000025f)
            return;

        _origin = center;
        foreach ((PrimitiveObjectToy toy, Vector3 offset) in _parts)
        {
            if (!toy.IsDestroyed)
                toy.Position = _origin + offset;
        }
    }

    public void Destroy()
    {
        foreach ((PrimitiveObjectToy toy, Vector3 _) in _parts)
            ToyFactory.Remove(toy);

        _parts.Clear();
    }

    private void Build()
    {
        Add(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.162f, 0.162f, 0.060f), Silver);
        Add(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.145f, 0.145f, 0.069f), Inside);
        Add(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.036f, 0.036f, 0.085f), Silver);

        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Vector3 petal = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0f) * 0.044f;
            Add(PrimitiveType.Sphere, petal, new Vector3(0.012f, 0.054f, 0.065f), Silver, i * 30f);
        }

        Add(PrimitiveType.Sphere, Vector3.up * 0.083f, new Vector3(0.022f, 0.028f, 0.023f), Silver);
        foreach (int side in new[] { -1, 1 })
            Add(PrimitiveType.Cube, new Vector3(side * 0.039f, 0.139f, 0f), new Vector3(0.006f, 0.124f, 0.006f), Silver, side * -39f);
    }

    private void Add(PrimitiveType type, Vector3 offset, Vector3 size, Color color, float angle = 0f)
    {
        PrimitiveObjectToy toy = PrimitiveObjectToy.Create(_origin + offset, Quaternion.Euler(0f, 0f, angle), size, null, false);
        toy.Type = type;
        toy.Color = color;
        toy.Flags = PrimitiveFlags.Visible;
        toy.Spawn();
        _parts.Add((toy, offset));
    }
}
