using System;
using CommandSystem;
using LabApi.Features.Wrappers;
using ScpExpansion.Systems;

namespace ScpExpansion.Commands;

/// <summary>Komenda gracza w konsoli (~): .294 kawa</summary>
[CommandHandler(typeof(ClientCommandHandler))]
public sealed class Scp294Command : ICommand
{
    public string Command => "294";

    public string[] Aliases => new[] { "scp294" };

    public string Description => "Zamawia napój w automacie SCP-294, np. .294 kawa";

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (!Player.TryGet(sender, out Player? player))
        {
            response = "Tylko dla graczy.";
            return false;
        }

        string order = string.Join(" ", arguments);
        if (order.Length == 0)
        {
            response = "Podaj nazwę płynu, np. .294 kawa";
            return false;
        }

        return Scp294Machine.TryOrder(player!, order, out response);
    }
}
