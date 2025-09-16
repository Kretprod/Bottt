using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MinimalTelegramBot;
using MinimalTelegramBot.Builder;
using MinimalTelegramBot.Handling;
using Telegram.Bot.Types.Enums;

var builder = BotApplication.CreateBuilder(args);
builder.Services.AddSingleton<GameService>();
builder.Services.AddLogging();

var bot = builder.Build();
var logger = bot.Services.GetRequiredService<ILogger<Program>>();

var gameService = bot.Services.GetRequiredService<GameService>();
gameService.LoadGames();

bot.HandleCommand("/start", (GameService gameService, BotRequestContext context) =>
{
    var result = gameService.StartGame(context.ChatId);
    if (result.IsError)
    {
        logger.LogWarning($"Ошибка при запуске игры для чата {context.ChatId}: {result.FirstError.Description}");
        return "Ошибка при запуске игры.";
    }
    return "Я загадал число от 1 до 100. Угадай! (Используй /help для справки)";
});

bot.HandleCommand("/help", () =>
{
    return @"
Правила игры:
- /start: Начать новую игру.
- Отправь число от 1 до 100, чтобы угадать.
- /stop: Остановить игру.
- /help: Показать эту справку.

Подсказки: 'Больше!' или 'Меньше!' помогут угадать.
";
});

bot.HandleCommand("/stop", (GameService gameService, BotRequestContext context) =>
{
    var result = gameService.StopGame(context.ChatId);
    if (result.IsError)
    {
        return result.FirstError.Description;
    }
    return result.Value;
});

bot.Handle((BotRequestContext context, GameService gameService) =>
{
    if (context.Update.Type != UpdateType.Message)
    {
        return null; // Игнорируем не-сообщения (например, стикеры)
    }

    var messageText = context.Update.Message?.Text;
    if (string.IsNullOrEmpty(messageText))
    {
        return "Пожалуйста, отправьте текстовое сообщение.";
    }

    if (!int.TryParse(messageText, out var guess))
    {
        return "Пожалуйста, введите число от 1 до 100.";
    }

    if (guess < 1 || guess > 100)
    {
        return "Число должно быть от 1 до 100.";
    }

    var result = gameService.GuessNumber(context.ChatId, guess);
    if (result.IsError)
    {
        return result.FirstError.Description;
    }

    return result.Value;
});

bot.Run();
