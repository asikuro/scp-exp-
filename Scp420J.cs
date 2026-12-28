using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using ScpExpansion.Systems;

namespace ScpExpansion.Items;

/// <summary>Klasa obiektu: „Czadowe!”. Artykuł jest żartem, więc efekt też.</summary>
public sealed class Scp420J : CustomItem
{
    private static readonly string[] Lines =
    {
        "Stary... a co, jeśli to MY jesteśmy w przechowalni?",
        "Hehe. „Keter”. Śmieszne słowo.",
        "Zjadłbyś całą SCP-330. Całą.",
        "Klasa obiektu: Czadowe! Całkowicie bezpieczne.",
        "Dr Clef właśnie skonfiskował resztę próbek.",
    };

    private static Scp420JConfig Cfg => Plugin.Cfg.Scp420J;

    public override string Id => "420-j";

    public override string Description => "Klasa obiektu: Czadowe!\nUżyj, żeby wyluzować.";

    protected override ItemType BaseItem => Cfg.BaseItem;

    protected override int Amount => Cfg.Amount;

    public override void OnUsed(PlayerUsedItemEventArgs ev)
    {
        Player player = ev.Player;
        player.CreateAhpProcess(25f, 75f, 0.5f, 0.7f, 0f, false);
        player.ApplyEffect<Slowness>(15, Cfg.Duration);
        player.ApplyEffect<Blurred>(1, Cfg.Duration * 0.4f);
        FatigueSystem.Clear(player);

        for (int i = 0; i * 5f < Cfg.Duration; i++)
        {
            string line = Lines[(i + player.PlayerId) % Lines.Length];
            ScpManager.RunLater(i * 5f, () =>
            {
                if (!player.IsDestroyed && player.IsAlive)
                    player.SendHint($"<color=#8fe06a><i>{line}</i></color>", 4.5f);
            });
        }
    }
}
