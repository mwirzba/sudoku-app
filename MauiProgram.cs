using Sudoku.Pages;
namespace Sudoku;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

public class App : Application
{
    protected override Window CreateWindow(IActivationState? state) => new(new NavigationPage(new MenuPage())
    {
        BarBackgroundColor = Theme.Background,
        BarTextColor = Theme.Text
    });
}

public static class Theme
{
    public static readonly Color Background = Color.FromArgb("#1B1E2E"), Cell = Color.FromArgb("#22263A"),
        Related = Color.FromArgb("#303A55"), Selected = Color.FromArgb("#1E90FF"),
        Line = Color.FromArgb("#9DB8DE"), Text = Color.FromArgb("#EAF2FF"),
        Accent = Color.FromArgb("#2F9BFF"), Error = Color.FromArgb("#FF6B6B"), Muted = Color.FromArgb("#8D9AB8");

    public static Button Button(string text, Action tap)
    {
        var b = new Button { Text = text, BackgroundColor = Cell, TextColor = Accent, CornerRadius = 8, Padding = 4 };
        b.Clicked += (_, _) => tap();
        return b;
    }
    public static Label Label(string text = "", double size = 14) => new() { Text = text, FontSize = size, TextColor = Text };
}
