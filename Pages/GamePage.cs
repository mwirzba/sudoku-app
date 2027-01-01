using Sudoku.Core;
namespace Sudoku.Pages;

public class GamePage : ContentPage, IDrawable
{
    readonly Game game;
    readonly GraphicsView board = new();
    readonly Label status = Theme.Label(), time = Theme.Label();
    readonly Button[] digits = new Button[9];
    readonly Button pause, pencilButton;
    readonly IDispatcherTimer timer;
    Window? window;
    int selected = -1;
    bool pencil, paused;

    public GamePage(Game g)
    {
        game = g;
        Title = g.Level.ToString();
        BackgroundColor = Theme.Background;
        board.Drawable = this;
        board.SizeChanged += (_, _) => { if (board.Width > 0) board.HeightRequest = board.Width; };
        board.StartInteraction += (_, e) =>
        {
            if (paused) return;
            var p = e.Touches[0];
            var size = board.Width / 9;
            selected = Math.Clamp((int)(p.Y / size), 0, 8) * 9 + Math.Clamp((int)(p.X / size), 0, 8);
            board.Invalidate();
        };
        pause = Theme.Button("Pauza", () => { paused = !paused; Refresh(); });
        pencilButton = Theme.Button("", () => { pencil = !pencil; Refresh(); });

        var pad = new Grid { ColumnSpacing = 3 };
        for (var i = 0; i < 9; i++)
        {
            var d = i + 1;
            digits[i] = Theme.Button("", () => Act(() => game.Enter(selected, d, pencil)));
            digits[i].FontSize = 20;
            digits[i].Padding = 0;
            digits[i].HeightRequest = 72;
            pad.ColumnDefinitions.Add(new());
            pad.Add(digits[i], i);
        }
        var actions = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new(), new(), new() } };
        actions.Add(Theme.Button("↶ Cofnij", () => { game.Undo(); Save(); }), 0);
        actions.Add(Theme.Button("⌫ Wymaż", () => Act(() => game.Erase(selected))), 1);
        actions.Add(pencilButton, 2);

        var top = new Grid { ColumnDefinitions = { new(), new(GridLength.Auto), new(GridLength.Auto) }, ColumnSpacing = 8 };
        top.Add(status, 0);
        top.Add(time, 1);
        top.Add(pause, 2);
        status.VerticalOptions = time.VerticalOptions = LayoutOptions.Center;

        Content = new ScrollView { Content = new VerticalStackLayout { Padding = 8, Spacing = 16,
            Children = { top, board, actions, pad } } };
        ToolbarItems.Add(new ToolbarItem("Porzuć", null, Abandon));

        timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (_, _) =>
        {
            if (paused || game.Status != Status.W_toku) return;
            game.Seconds++;
            time.Text = MenuPage.Format(game.Seconds);
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        window = Window;
        window.Stopped += OnStopped;
        window.Resumed += OnResumed;
        timer.Start();
        Refresh();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (window != null) { window.Stopped -= OnStopped; window.Resumed -= OnResumed; }
        timer.Stop();
        Store.Save();
    }

    void OnStopped(object? s, EventArgs e) { timer.Stop(); Store.Save(); }
    void OnResumed(object? s, EventArgs e) => timer.Start();

    async void Abandon()
    {
        if (game.Status != Status.W_toku || !await DisplayAlertAsync("Porzucić grę?", "Trafi na tablicę wyników.", "Porzuć", "Anuluj")) return;
        game.Status = Status.Porzucona;
        Store.Save();
        await Navigation.PopAsync();
    }

    async void Act(Action move)
    {
        if (selected < 0 || paused || game.Status != Status.W_toku) return;
        move();
        Save();
        if (game.Status == Status.Wygrana)
        {
            await DisplayAlertAsync("Wygrana!", $"Czas {MenuPage.Format(game.Seconds)}, błędy: {game.Errors}", "OK");
            await Navigation.PopAsync();
        }
    }

    void Save() { Store.Save(); Refresh(); }

    void Refresh()
    {
        var filled = Enumerable.Range(0, 81).Count(i => game.Puzzle[i] == 0 && game.Values[i] == game.Solution[i]);
        status.Text = $"✓ {filled}/{game.Puzzle.Count(v => v == 0)}   Błędy: {game.Errors}";
        time.Text = MenuPage.Format(game.Seconds);
        pause.Text = paused ? "Wznów" : "Pauza";
        pencilButton.Text = pencil ? "✎ Ołówek: wł." : "✎ Ołówek";
        pencilButton.BackgroundColor = pencil ? Theme.Related : Theme.Cell;
        for (var i = 0; i < 9; i++)
            digits[i].Text = $"{i + 1}\n{Math.Max(0, 9 - Enumerable.Range(0, 81).Count(c => game.Values[c] == i + 1 && game.Solution[c] == i + 1))}";
        board.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var s = rect.Width / 9;
        for (var i = 0; i < 81; i++)
        {
            float x = i % 9 * s, y = i / 9 * s;
            canvas.FillColor = i == selected ? Theme.Selected
                : selected >= 0 && Game.Related(i, selected) ? Theme.Related : Theme.Cell;
            canvas.FillRectangle(x, y, s, s);
            if (paused) continue;
            var v = game.Values[i];
            if (v != 0)
            {
                canvas.FontSize = s * .65f;
                canvas.FontColor = v != game.Solution[i] ? Theme.Error : game.Puzzle[i] != 0 ? Theme.Text : Theme.Accent;
                if (i == selected && v == game.Solution[i]) canvas.FontColor = Theme.Text;
                canvas.DrawString(v.ToString(), x, y, s, s, HorizontalAlignment.Center, VerticalAlignment.Center);
            }
            else
            {
                canvas.FontSize = s * .25f;
                canvas.FontColor = i == selected ? Theme.Text : Theme.Muted;
                for (var d = 1; d <= 9; d++)
                    if ((game.Notes[i] & (1 << d)) != 0)
                        canvas.DrawString(d.ToString(), x + (d - 1) % 3 * s / 3, y + (d - 1) / 3 * s / 3, s / 3, s / 3,
                            HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
        canvas.StrokeColor = Theme.Line;
        for (var i = 0; i <= 9; i++)
        {
            canvas.StrokeSize = i % 3 == 0 ? 2.5f : .5f;
            var p = Math.Clamp(i * s, 1, rect.Width - 1);
            canvas.DrawLine(p, 0, p, rect.Width);
            canvas.DrawLine(0, p, rect.Width, p);
        }
    }
}
