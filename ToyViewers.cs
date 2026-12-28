using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LabApi.Features.Wrappers;
using Mirror;
using Logger = LabApi.Features.Console.Logger;

namespace ScpExpansion.Core;

/// <summary>
/// Wysyła znaczniki modeli tylko wybranym graczom. Domyślnie nie dostaje ich nikt, więc nie zdradzą SCP-966.
/// Mirror nie udostępnia tych pól i metod publicznie, więc sięgamy po nie przez refleksję.
/// </summary>
public sealed class ToyViewers
{
    /// <summary>Ile brył gracz dostaje w jednym kroku (0,1 s), żeby duży model nie przyciął gry ani nie zapchał łącza.</summary>
    private const int BatchSize = 120;

    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly FieldInfo? Visibility =
        typeof(NetworkIdentity).GetField("visibility", Any) ?? typeof(NetworkIdentity).GetField("visible", Any);
    private static readonly FieldInfo? Observers = typeof(NetworkIdentity).GetField("observers", Any);
    private static readonly MethodInfo? AddObserver = Find(typeof(NetworkIdentity), "AddObserver", 1);
    private static readonly MethodInfo? RemoveObserver = Find(typeof(NetworkIdentity), "RemoveObserver", 1);
    private static readonly MethodInfo? RemoveFromObserving = Find(typeof(NetworkConnectionToClient), "RemoveFromObserving", 2);

    private readonly List<NetworkIdentity> _identities = new();

    /// <summary>Ile pierwszych brył gracz już widzi.</summary>
    private readonly Dictionary<Player, int> _shown = new();

    /// <summary>False, jeśli wersja gry nie pozwala ukrywać brył. Wtedy modelu nie wolno tworzyć.</summary>
    public static bool IsSupported
    {
        get
        {
            bool supported = Visibility is { FieldType.IsEnum: true }
                && Enum.GetNames(Visibility.FieldType).Contains("ForceHidden")
                && Observers != null && AddObserver != null && RemoveObserver != null && RemoveFromObserving != null;
            if (!supported)
                Logger.Warn("Ta wersja gry nie pozwala wybrać, kto widzi modele SCP, więc są wyłączone.");
            return supported;
        }
    }

    /// <summary>Tworzy bryłę w sieci, nie wysyłając jej nikomu. Rodzica trzeba dodać przed dziećmi.</summary>
    public void SpawnHidden(AdminToy toy)
    {
        NetworkIdentity identity = toy.Base.netIdentity;
        Visibility!.SetValue(identity, Enum.Parse(Visibility.FieldType, "ForceHidden"));
        toy.Spawn();

        if (Observers!.GetValue(identity) is not ICollection { Count: 0 })
            throw new InvalidOperationException("Bryła modelu trafiła do graczy mimo ukrycia.");

        _identities.Add(identity);
    }

    public void Update(Func<Player, bool> canSee)
    {
        foreach (Player player in _shown.Keys.Where(p => p.IsDestroyed).ToArray())
            _shown.Remove(player);

        foreach (Player player in Player.ReadyList.Where(p => !p.IsDummy).ToArray())
        {
            int shown = _shown.TryGetValue(player, out int count) ? count : 0;
            if (canSee(player))
                Show(player, shown);
            else if (shown > 0)
                Hide(player, shown);
        }
    }

    private void Show(Player player, int shown)
    {
        int target = Math.Min(_identities.Count, shown + BatchSize);
        if (target == shown)
            return;

        object[] connection = { player.ConnectionToClient };
        for (int i = shown; i < target; i++)
        {
            if (_identities[i] != null)
                AddObserver!.Invoke(_identities[i], connection);
        }

        _shown[player] = target;
    }

    // Ukrywanie zawsze od razu i w całości.
    private void Hide(Player player, int shown)
    {
        NetworkConnectionToClient connection = player.ConnectionToClient;
        for (int i = shown - 1; i >= 0; i--)
        {
            if (_identities[i] == null)
                continue;

            RemoveObserver!.Invoke(_identities[i], new object[] { connection });
            RemoveFromObserving!.Invoke(connection, new object[] { _identities[i], false });
        }

        _shown.Remove(player);
    }

    private static MethodInfo? Find(Type type, string name, int parameters) =>
        type.GetMethods(Any).FirstOrDefault(method => method.Name == name && method.GetParameters().Length == parameters);
}
