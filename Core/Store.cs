using System.Text.Json;
namespace Sudoku.Core;

public static class Store
{
    static readonly string FilePath = Path.Combine(FileSystem.AppDataDirectory, "games.json");
    static List<Game>? games;
    public static List<Game> Games => games ??= Load();

    static List<Game> Load()
    {
        if (!File.Exists(FilePath)) return [];
        try { return JsonSerializer.Deserialize<List<Game>>(File.ReadAllText(FilePath)) ?? []; }
        catch (JsonException)
        {
            File.Copy(FilePath, FilePath + ".bak", true);   // nie nadpisuj uszkodzonych danych
            return [];
        }
    }

    public static void Save()
    {
        File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(Games));
        File.Move(FilePath + ".tmp", FilePath, true);
    }
}
