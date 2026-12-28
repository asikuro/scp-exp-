using System;
using LabApi.Features;
using LabApi.Loader.Features.Plugins;
using ScpExpansion.Core;

namespace ScpExpansion;

public sealed class Plugin : Plugin<Config>
{
    public static Plugin Instance { get; private set; } = null!;

    public static Config Cfg => Instance.Config!;

    public override string Name => "ScpExpansion";

    public override string Description => "Dodaje nowe grywalne SCP, przedmioty SCP i automat SCP-294.";

    public override string Author => "ScpExpansion";

    public override Version RequiredApiVersion { get; } = new(LabApiProperties.CompiledVersion);

    public override void Enable()
    {
        Instance = this;
        EventHandlers.Register();
        KeyBinds.Register();
        ScpManager.Start();
    }

    public override void Disable()
    {
        EventHandlers.Unregister();
        KeyBinds.Unregister();
        ScpManager.Stop();
    }
}
