using System.Linq;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using UnityEngine;

namespace ScpExpansion.Systems;

/// <summary>Pluszowy miś z kul: wygląd SCP-1048 i jego kopii.</summary>
public sealed class BearModel
{
    private static readonly (Vector3 Offset, float Size)[] Parts =
    {
        (new Vector3(0f, 0.22f, 0f), 0.36f),
        (new Vector3(0f, 0.48f, 0f), 0.28f),
        (new Vector3(0.11f, 0.61f, 0f), 0.11f),
        (new Vector3(-0.11f, 0.61f, 0f), 0.11f),
        (new Vector3(0f, 0.45f, 0.13f), 0.11f),
        (new Vector3(0.18f, 0.28f, 0.05f), 0.13f),
        (new Vector3(-0.18f, 0.28f, 0.05f), 0.13f),
        (new Vector3(0.1f, 0.07f, 0.08f), 0.15f),
        (new Vector3(-0.1f, 0.07f, 0.08f), 0.15f),
    };

    private readonly PrimitiveObjectToy[] _toys;
    private readonly float _scale;

    public BearModel(Color color, float scale)
    {
        _scale = scale;
        _toys = Parts
            .Select(part => ToyFactory.Moving(PrimitiveType.Sphere, Vector3.zero, Vector3.one * (part.Size * scale), color))
            .ToArray();
    }

    public void Place(Vector3 feet, Vector3 forward)
    {
        forward.y = 0f;
        Quaternion rotation = forward.sqrMagnitude < 0.001f ? Quaternion.identity : Quaternion.LookRotation(forward);
        for (int i = 0; i < _toys.Length; i++)
        {
            if (!_toys[i].IsDestroyed)
                _toys[i].Position = feet + (rotation * (Parts[i].Offset * _scale));
        }
    }

    public void Destroy()
    {
        foreach (PrimitiveObjectToy toy in _toys)
            ToyFactory.Remove(toy);
    }
}
