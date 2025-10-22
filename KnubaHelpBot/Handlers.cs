using KnubaHelpBot.Enums;
using KnubaHelpBot.Lib;
using KnubaHelpBot.Models;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace KnubaHelpBot;

public static class Handlers
{
    private static readonly Dictionary<string, Func<ITelegramBotClient, Message, Task>> Commands = new()
    {
        ["/start"] = HandleStartAsync,
        ["Заповнити анкету про допомогу."] = HandleFillHelpFormAsync,
        ["/getStats"] = HandleSendFormsCsvAsync
    };
    
    private static readonly ReplyKeyboardMarkup NoPhotosKeyboard = new ReplyKeyboardMarkup([
        ["Немає фотографій."]
    ])
    {
        ResizeKeyboard = true
    };

    public static async Task HandleIncomingMessageAsync(
        ITelegramBotClient bot,
        Message msg
    )
    {
            await using var context = new BotDbContext();
            var activeForm = await context.HelpForms
                .FirstOrDefaultAsync(u => u.TelegramId == msg.From!.Id && u.IsActive);
            
            if (activeForm is not null)
            {
                Console.WriteLine("[DEBUG] Routing to HandleFillHelpFormAsync");
                await Handlers.HandleFillHelpFormAsync(bot, msg);
                return;
            }
        
            if (msg.Text != null && Commands.TryGetValue(msg.Text, out var action))
            {
                Console.WriteLine($"[DEBUG] Command matched: {msg.Text}");
                await action(bot, msg);
                return;
            }

            Console.WriteLine($"[DEBUG] Unknown command: {msg.Text}");
            await bot.SendMessage(msg.Chat, "Невідома команда.");
    }
    
    public static async Task HandleStartAsync(
        ITelegramBotClient bot,
        Message msg
    )
    {
        var keyboard = new ReplyKeyboardMarkup([
            ["Заповнити анкету про допомогу."]
        ])
        {
            ResizeKeyboard = true
        };

        await using var db = new BotDbContext();
        
        var form = await db.HelpForms
            .Include(f => f.Files)
            .FirstOrDefaultAsync(f => f.TelegramTag == "@" + msg.From!.Username
                                      && f.IsActive) ?? new HelpForm()
        {
            TelegramTag = "@" + msg.From!.Username,
            IsActive = true,
            TelegramId = msg.From.Id,
        };

        db.HelpForms.Add(form);
        await db.SaveChangesAsync();

        await bot.SendMessage(
            chatId: msg.Chat,
            text: MessageTexts.StartText,
            replyMarkup: keyboard
        );
    }

    public static async Task HandleFillHelpFormAsync(
        ITelegramBotClient bot,
        Message msg
    )
    {
        await using var db = new BotDbContext();
        var userId = msg.Chat.Id;
        var form = await db.HelpForms
            .Include(f => f.Files)
            .FirstOrDefaultAsync(f => f.TelegramId == msg.From!.Id
                                 && f.IsActive);
        

        switch ((FormStepEnum)form!.Step)
        {
            case FormStepEnum.FullName:
                await bot.SendMessage(
                    chatId: msg.Chat.Id,
                    text: "Введіть ваше ПІБ",
                    replyMarkup: new ReplyKeyboardRemove()
                    );
                form.Step++;
                break;
            case FormStepEnum.Group:
                var setNameRes = form.SetName(msg.Text);
                if (setNameRes != null)
                {
                    await bot.SendMessage(userId, setNameRes);
                    return;
                }

                form.Step++;
                await bot.SendMessage(userId, "📘 Вкажи свою групу (наприклад, АР-22):");
                break;

            case FormStepEnum.Wishes:
                var setGroupRes = form.SetGroup(msg.Text);
                if (setGroupRes != null)
                {
                    await bot.SendMessage(userId, setGroupRes);
                    return;
                }

                form.Step++;
                await bot.SendMessage(userId, "💬 Опиши коротко, у чому тобі потрібна допомога:");
                break;

            case FormStepEnum.Photos:
                form.Wishes = msg.Text;
                form.Step++;

                await bot.SendMessage(
                    chatId: msg.Chat,
                    text: "Ви можете надіслати фотографії до вашої форми," +
                          "або нажміть на \"В мене немає фотографій\".",
                    replyMarkup: NoPhotosKeyboard
                );
                break;
            case FormStepEnum.End:
                if (msg.Photo?.Length > 0)
                {
                    var largestPhoto = msg.Photo[^1];
                    var file = await bot.GetFile(largestPhoto.FileId);

                    if (file.FilePath != null)
                    {
                        using var ms = new MemoryStream();
                        await bot.DownloadFile(file.FilePath, ms);
                        form.Files.Add(new HelpFormFile { FileData = ms.ToArray(), FileType = "photo" });
                    }
                }

                if (msg.Document != null)
                {
                    var file = await bot.GetFile(msg.Document.FileId);
                    if (file.FilePath != null)
                    {
                        using var ms = new MemoryStream();
                        await bot.DownloadFile(file.FilePath, ms);
                        form.Files.Add(new HelpFormFile { FileData = ms.ToArray(), FileType = "document" });
                    }
                }

                if (msg.Text != null && msg.Text.Contains("немає фотографій", StringComparison.OrdinalIgnoreCase))
                    form.Step++;
                else
                    await bot.SendMessage(
                        chatId: msg.Chat,
                        text: "Фотографія прикріплена. Надішліть ще, або натисніть на \"Немає фотографій\".",
                        replyMarkup: NoPhotosKeyboard
                    );
                break;
        }

        if ((FormStepEnum)form.Step > FormStepEnum.End)
        {
            form.IsActive = false;
            await db.SaveChangesAsync();

            await bot.SendMessage(
                chatId: msg.Chat,
                text: "✅ Дякуємо! Ми отримали твоє звернення й скоро зв’яжемось.",
                replyMarkup: new ReplyKeyboardRemove()
            );

            Console.WriteLine($"[HELP FORM] {form.FullName} ({form.Group}): {form.Wishes}");
        }
        else
        {
            await db.SaveChangesAsync();
        }
    }

    public static async Task HandleSendFormsCsvAsync(
        ITelegramBotClient bot,
        Message msg)
    {
        var username = msg.From!.Username;
        if (username != null && !Permissions.IsAllowedToGetStats(username))
        {
            await bot.SendMessage(msg.Chat.Id, "Вам не дозволено отримувати статистику");
            return;
        }
        
        await bot.SendMessage(msg.Chat.Id, "Надсилаю вам файл, зачекайте.");
        await using var stream = await ExcelExporter.ExportToExcelAsync();

        var fileName = "Data from: " + DateTime.Now + ".xlsx";
        await bot.SendDocument(
            msg.Chat.Id,
            InputFile.FromStream(stream, fileName));
    }
}