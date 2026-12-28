using System;
using System.Linq;
using CommandSystem;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using ScpExpansion.Items;
using ScpExpansion.Systems;

namespace ScpExpansion.Commands;

[CommandHandler(typeof(RemoteAdminCommandHandler))]
public sealed class ScpxCommand : ICommand
{
    private static string Usage =>
        "Użycie:\nscpx list\nscpx spawn <id SCP> [id gracza] [here]\nscpx item <id SCP> [id gracza]\nscpx 294 (stawia automat przed tobą)\nscpx remove [id gracza]"
        + $"\nGrywalne: {PlayableIds}\nPrzedmioty: {ItemIds}";

    private static string PlayableIds => string.Join(", ", ScpRegistry.All.Select(entry => entry.Id));

    private static string ItemIds => "427, " + string.Join(", ", CustomItems.All.Select(item => item.Id));

    public string Command => "scpx";

    public string[] Aliases => Array.Empty<string>();

    public string Description => "Zarządzanie SCP z pluginu ScpExpansion.";

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (!sender.CheckPermission(PlayerPermissions.PlayersManagement))
        {
            response = "Brak uprawnień (PlayersManagement).";
            return false;
        }

        string[] args = arguments.ToArray();
        switch (args.FirstOrDefault()?.ToLowerInvariant())
        {
            case "list":
                response = ScpManager.All.Count == 0
                    ? "Brak aktywnych SCP z pluginu."
                    : string.Join("\n", ScpManager.All.Select(s => $"{s.DisplayName}: [{s.Player.PlayerId}] {s.Player.Nickname}, HP {s.Player.Health:0}"));
                return true;
            case "spawn" when args.Length >= 2:
                return Spawn(args, sender, out response);
            case "item" when args.Length >= 2:
                return GiveItem(args, sender, out response);
            case "294":
                return PlaceMachine(sender, out response);
            case "remove":
                return Remove(args, sender, out response);
            default:
                response = Usage;
                return false;
        }
    }

    private static bool Spawn(string[] args, ICommandSender sender, out string response)
    {
        ScpEntry? entry = ScpRegistry.Find(args[1]);
        if (entry == null)
        {
            response = $"Dostępne SCP: {PlayableIds}.";
            return false;
        }

        if (!TryGetTarget(args, 2, sender, out Player? player, out response))
            return false;

        bool here = args.Skip(2).Any(a => a.Equals("here", StringComparison.OrdinalIgnoreCase));

        // "here" = pozycja admina, dzięki czemu można ustawić manekina obok siebie.
        UnityEngine.Vector3? position = here ? Player.Get(sender)?.Position : SpawnPoints.Random(entry.Zone);
        CustomScp scp = entry.Create();
        ScpManager.Spawn(player!, scp, position);
        response = $"{player!.Nickname} gra teraz jako {scp.DisplayName}.";
        return true;
    }

    private static bool GiveItem(string[] args, ICommandSender sender, out string response)
    {
        CustomItem? item = CustomItems.Find(args[1]);
        if (item == null && args[1] != "427")
        {
            response = $"Dostępne przedmioty: {ItemIds}.";
            return false;
        }

        if (!TryGetTarget(args, 2, sender, out Player? player, out response))
            return false;

        bool given = item?.Give(player!) ?? Scp427Item.Give(player!);
        response = given ? $"{player!.Nickname} otrzymuje SCP-{args[1]}." : "Nie udało się dodać przedmiotu (pełny ekwipunek lub zła rola).";
        return given;
    }

    private static bool PlaceMachine(ICommandSender sender, out string response)
    {
        if (Player.Get(sender) is not { IsAlive: true } player)
        {
            response = "Musisz być żywy na serwerze.";
            return false;
        }

        Scp294Machine.PlaceInFrontOf(player);
        response = "SCP-294 stoi przed tobą.";
        return true;
    }

    private static bool Remove(string[] args, ICommandSender sender, out string response)
    {
        if (!TryGetTarget(args, 1, sender, out Player? player, out response))
            return false;

        if (ScpManager.Get(player) == null)
        {
            response = "Ten gracz nie jest SCP z pluginu.";
            return false;
        }

        player!.SetRole(PlayerRoles.RoleTypeId.Spectator);
        response = "Usunięto.";
        return true;
    }

    private static bool TryGetTarget(string[] args, int index, ICommandSender sender, out Player? player, out string response)
    {
        bool hasId = args.Length > index && !args[index].Equals("here", StringComparison.OrdinalIgnoreCase);
        player = !hasId ? Player.Get(sender)
            : int.TryParse(args[index], out int id) ? Player.Get(id)
            : null;

        response = player == null ? "Nie znaleziono gracza. Podaj jego ID z Remote Admin." : string.Empty;
        return player != null;
    }
}
