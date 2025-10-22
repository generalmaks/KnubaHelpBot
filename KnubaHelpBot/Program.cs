using KnubaHelpBot;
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
        Console.WriteLine($"[DEBUG] At: {DateTime.Now}");
        
        await Handlers.HandleIncomingMessageAsync(bot, msg);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[ERROR] Exception: {ex.Message}");
        Console.WriteLine($"[ERROR] Stack trace: {ex.StackTrace}");
    }
}