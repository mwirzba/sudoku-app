using Sudoku.Core;
namespace Sudoku.Pages;

public class MenuPage : ContentPage
{
    readonly VerticalStackLayout list = new() { Padding = 16, Spacing = 10 };
    bool busy;

    public MenuPage()
    {
        Title = "Sudoku";
        BackgroundColor = Theme.Background;
        Content = new ScrollView { Content = list };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        busy = false;
        list.Clear();
        list.Add(Theme.Label("Nowa gra", 22));
        foreach (var level in Enum.GetValues<Level>())
            list.Add(Theme.Button(level.ToString(), () => Start(level)));

        list.Add(Theme.Label("Wczytaj grę", 22));
        var open = Store.Games.Where(g => g.Status == Status.W_toku).OrderByDescending(g => g.Started).ToList();
        if (open.Count == 0) list.Add(Theme.Label("Brak niedokończonych gier."));
        foreach (var g in open)
            list.Add(Theme.Button($"{g.Level}, {g.Started:dd.MM HH:mm}, czas {Format(g.Seconds)}", () => Open(g)));

        list.Add(Theme.Label("Tablica wyników", 22));
        var done = Store.Games.Where(g => g.Status != Status.W_toku).OrderByDescending(g => g.Started).ToList();
        if (done.Count == 0) list.Add(Theme.Label("Zakończone gry pojawią się tutaj."));
        foreach (var g in done)
            list.Add(Theme.Label($"{g.Started:dd.MM.yyyy}  {g.Level}  {Format(g.Seconds)}  błędy: {g.Errors}  {g.Status}"));
    }

    public static string Format(int s) => $"{s / 60:00}:{s % 60:00}";

    async void Start(Level level)
    {
        if (busy) return;
        busy = true;
        Title = "Generuję planszę…";
        var game = await Task.Run(() => Game.Create(level));
        Title = "Sudoku";
        Store.Games.Add(game);
        Store.Save();
        await Navigation.PushAsync(new GamePage(game));
    }

    async void Open(Game g)
    {
        if (busy) return;
        busy = true;
        await Navigation.PushAsync(new GamePage(g));
    }
}
