using KnubaHelpBot;
using KnubaHelpBot.Database;
using KnubaHelpBot.Lib;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

var config = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .Build();

var token = config["Bot:Token"];

if (string.IsNullOrEmpty(token))
{
    Console.Error.WriteLine("Telegram token is missing!");
    return;
}

using var cts = new CancellationTokenSource();
var bot = new TelegramBotClient(token, cancellationToken: cts.Token);
var context = new BotDbContext();

var commands = new Dictionary<string, Func<Message, Task>>
{
    ["/start"] = async (msg) => await Handlers.HandleStartAsync(bot, msg),
    ["Заповнити анкету про допомогу."] = async (msg) => await Handlers.HandleFillHelpFormAsync(bot, msg),
    ["/getStats"] = async (msg) => await Handlers.HandleSendFormsCsvAsync(bot, msg)
};

bot.OnMessage += OnMessage;

var me = await bot.GetMe();
Console.WriteLine($"🤖 Bot {me.Username} is running...");
Console.ReadLine();
cts.Cancel();
return;

async Task OnMessage(Message msg, UpdateType type)
{
    try
    {
        Console.WriteLine($"[DEBUG] Received message: {msg.Text ?? "(no text)"}");
        Console.WriteLine($"[DEBUG] From user: {msg.From?.Id} (@{msg.From?.Username})");
        
        await using var context = new BotDbContext();
        var activeForm = await context.HelpForms
            .FirstOrDefaultAsync(u => u.TelegramId == msg.From!.Id && u.IsActive);
        
        if (activeForm is not null)
        {
            Console.WriteLine("[DEBUG] Routing to HandleFillHelpFormAsync");
            await Handlers.HandleFillHelpFormAsync(bot, msg);
            return;
        }
        
        if (msg.Text != null && commands.TryGetValue(msg.Text, out var action))
        {
            Console.WriteLine($"[DEBUG] Command matched: {msg.Text}");
            await action(msg);
            return;
        }

        Console.WriteLine($"[DEBUG] Unknown command: {msg.Text}");
        await bot.SendMessage(msg.Chat, "Невідома команда.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[ERROR] Exception: {ex.Message}");
        Console.WriteLine($"[ERROR] Stack trace: {ex.StackTrace}");
    }
}