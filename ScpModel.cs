using System;
using GameCore;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using PrimitiveFlags = AdminToys.PrimitiveFlags;

namespace ScpExpansion.Systems;

/// <summary>Numery zgadzają się z modami klienta: reszta z dzielenia licznika ruchów przez 3.</summary>
public enum ModelMove
{
    Special = 0,
    Attack1 = 1,
    Attack2 = 2,
}

/// <summary>Po czym mod klienta poznaje, który model pokazać.</summary>
public sealed class ModelSpec(string name, float mark, float scaleZ)
{
    public string Name { get; } = name;

    /// <summary>Skala X znacznika, inna dla każdego modelu.</summary>
    public float Mark { get; } = mark;

    /// <summary>Skala Z: mod 682 czyta z niej wielkość, a mod 966 oczekuje drugi raz znacznika.</summary>
    public float ScaleZ { get; } = scaleZ;
}

/// <summary>
/// Oryginalny model 3D pokazywany przez mod klienta (SCP0966.Client, SCP0682.Client).
/// Serwer wysyła tylko niewidzialny znacznik: pozycję, kierunek i stan zapisany w skali Y
/// (1 + numer ruchu + 0.5 podczas walki). Siatka, tekstura i animacje są u gracza.
/// </summary>
public sealed class ScpModel
{
    private readonly ModelSpec _spec;
    private readonly ToyViewers _viewers = new();
    private PrimitiveObjectToy? _marker;
    private int _move;

    private ScpModel(ModelSpec spec)
    {
        _spec = spec;
    }

    /// <returns>Null, jeśli modelu nie da się pokazać. SCP zachowuje wtedy wygląd z gry.</returns>
    public static ScpModel? Create(ModelSpec spec, Vector3 feet)
    {
        if (ConfigFile.ServerConfig.GetBool("online_mode", true))
        {
            Logger.Warn($"{spec.Name}: oryginalny model wymaga Offline Mode (online_mode: false w config_gameplay.txt). Używam wyglądu z gry.");
            return null;
        }

        if (!ToyViewers.IsSupported)
            return null;

        ScpModel model = new(spec);
        try
        {
            model.Build(feet);
            return model;
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
            model.Destroy();
            return null;
        }
    }

    public void Play(ModelMove move)
    {
        do
        {
            _move = _move >= 60 ? 1 : _move + 1;
        }
        while (_move % 3 != (int)move);
    }

    public void Update(Vector3 feet, float yaw, bool combat, Func<Player, bool> canSee)
    {
        _viewers.Update(canSee);
        if (_marker is not { IsDestroyed: false })
            return;

        _marker.Position = feet;
        _marker.Rotation = Quaternion.Euler(0f, yaw, 0f);

        Vector3 scale = new(_spec.Mark, 1f + _move + (combat ? 0.5f : 0f), _spec.ScaleZ);
        if (_marker.Scale != scale)
            _marker.Scale = scale;
    }

    public void Destroy()
    {
        ToyFactory.Remove(_marker);
        _marker = null;
    }

    private void Build(Vector3 feet)
    {
        _marker = PrimitiveObjectToy.Create(feet, Quaternion.identity, new Vector3(_spec.Mark, 1f, _spec.ScaleZ), null, false);
        _marker.Flags = PrimitiveFlags.None;
        _marker.MovementSmoothing = 60;
        _marker.SyncInterval = 0f;
        _viewers.SpawnHidden(_marker);
    }
}
