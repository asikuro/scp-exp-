using System;
using System.Linq;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using UserSettings.ServerSpecific;

namespace ScpExpansion.Core;

/// <summary>
/// Klawisz drugiej zdolności w ustawieniach serwera. Gra nie wysyła serwerowi zwykłych kliknięć PPM,
/// więc każdy gracz musi raz przypisać go u siebie.
/// </summary>
public static class KeyBinds
{
    // Dowolna liczba, której nie użyje inny plugin.
    private const int SecondAbilityId = 835427;

    private static ServerSpecificSettingBase[] _settings = Array.Empty<ServerSpecificSettingBase>();

    public static void Register()
    {
        _settings = new ServerSpecificSettingBase[]
        {
            new SSGroupHeader("ScpExpansion", false, "Sterowanie SCP z pluginu"),
            new SSKeybindSetting(
                SecondAbilityId, "Druga zdolność SCP", KeyCode.Mouse1, true, false,
                "SCP-835-JP: teleport. Sugerowany klawisz: prawy przycisk myszy."),
        };

        // Dopisujemy się do ustawień innych pluginów, zamiast je zastępować.
        ServerSpecificSettingsSync.DefinedSettings = (ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>())
            .Concat(_settings)
            .ToArray();
        ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnValueReceived;
        Refresh();
    }

    public static void Unregister()
    {
        ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnValueReceived;
        ServerSpecificSettingsSync.DefinedSettings = (ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>())
            .Except(_settings)
            .ToArray();
        Refresh();
    }

    // Przy starcie serwera nie ma jeszcze komu wysyłać; gracze dostaną ustawienia po dołączeniu.
    private static void Refresh()
    {
        if (NetworkServer.active)
            ServerSpecificSettingsSync.SendToAll();
    }

    private static void OnValueReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
    {
        if (setting is not SSKeybindSetting { SyncIsPressed: true } key || key.SettingId != SecondAbilityId)
            return;

        if (ScpManager.Get(Player.Get(hub)) is { IsReady: true } scp)
            scp.OnSecondAbility();
    }
}
