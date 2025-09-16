using System.Collections.Concurrent;
using System.Text.Json;
using ErrorOr;

public class GameService
{
    private readonly ConcurrentDictionary<long, GameState> _games = new();
    private readonly ILogger<GameService> _logger;
    private const string FilePath = "games.json";

    public GameService(ILogger<GameService> logger)
    {
        _logger = logger;
    }

    public void LoadGames()
    {
        if (File.Exists(FilePath))
        {
            try
            {
                var json = File.ReadAllText(FilePath);
                var games = JsonSerializer.Deserialize<Dictionary<long, GameState>>(json);
                if (games != null)
                {
                    foreach (var kvp in games)
                    {
                        _games[kvp.Key] = kvp.Value;
                    }
                }
                _logger.LogInformation("Состояния игр загружены из файла.");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Ошибка при загрузке состояний: {ex.Message}");
            }
        }
    }

    private void SaveGames()
    {
        try
        {
            var json = JsonSerializer.Serialize(_games.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));
            File.WriteAllText(FilePath, json);
            _logger.LogInformation("Состояния игр сохранены в файл.");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Ошибка при сохранении состояний: {ex.Message}");
        }
    }

    public ErrorOr<int> StartGame(long chatId)
    {
        var number = Random.Shared.Next(1, 101);
        _games[chatId] = new GameState { SecretNumber = number, Attempts = 0 };
        SaveGames();
        _logger.LogInformation($"Новая игра для чата {chatId}: число {number}");
        return number;
    }

    public ErrorOr<string> GuessNumber(long chatId, int guess)
    {
        if (!_games.TryGetValue(chatId, out var state))
        {
            return Error.NotFound("GameNotStarted", "Игра не начата. Используйте /start.");
        }

        state.Attempts++;
        _logger.LogInformation($"Чат {chatId}: попытка {state.Attempts}, число {guess}");

        if (guess < state.SecretNumber)
        {
            SaveGames();
            return $"Больше! Попыток: {state.Attempts}";
        }
        if (guess > state.SecretNumber)
        {
            SaveGames();
            return $"Меньше! Попыток: {state.Attempts}";
        }

        var message = $"Поздравляю! Ты угадал число {state.SecretNumber} за {state.Attempts} попыток!";
        _games.TryRemove(chatId, out _);
        SaveGames();
        return message;
    }

    public ErrorOr<string> StopGame(long chatId)
    {
        if (!_games.TryGetValue(chatId, out var state))
        {
            return Error.NotFound("GameNotStarted", "Игра не начата.");
        }

        var message = $"Игра остановлена. Загаданное число было {state.SecretNumber}. Попыток: {state.Attempts}.";
        _games.TryRemove(chatId, out _);
        SaveGames();
        _logger.LogInformation($"Игра остановлена для чата {chatId}");
        return message;
    }
}
