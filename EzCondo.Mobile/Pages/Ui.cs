using Microsoft.Maui.Controls.Shapes;

namespace EzCondo.Mobile.Pages;

/// <summary>
/// Các component trình bày dùng chung của mobile.
/// Lớp này chỉ chứa UI; không gọi API và không biết về entity/DbContext.
/// </summary>
public static class Ui
{
    public static readonly Color Primary = Color.FromArgb("#003E80");
    public static readonly Color Blue = Color.FromArgb("#0051D5");
    public static readonly Color Ink = Color.FromArgb("#131B2E");
    public static readonly Color Muted = Color.FromArgb("#687080");
    public static readonly Color Background = Color.FromArgb("#FAF8FF");
    public static readonly Color Soft = Color.FromArgb("#EAEDFF");
    public static readonly Color BlueLight = Color.FromArgb("#B4CDFF");

    public static Label Text(
        string text,
        double size = 15,
        Color? color = null,
        bool bold = false) => new()
        {
            Text = text,
            FontSize = size,
            FontFamily = "Jakarta",
            TextColor = color ?? Ink,
            FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
            LineBreakMode = LineBreakMode.WordWrap
        };

    public static VerticalStackLayout Stack(params View[] children)
    {
        var stack = new VerticalStackLayout { Spacing = 12 };
        foreach (var child in children)
        {
            stack.Add(child);
        }

        return stack;
    }

    public static Border Card(params View[] children) => new()
    {
        BackgroundColor = Colors.White,
        Stroke = Color.FromArgb("#F0EDF7"),
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = 18 },
        Padding = 16,
        Content = Stack(children)
    };

    public static Button Action(
        string text,
        Func<Task> action,
        bool secondary = false)
    {
        var button = new Button
        {
            Text = text,
            AutomationId = text,
            BackgroundColor = secondary ? Soft : Primary,
            TextColor = secondary ? Primary : Colors.White,
            FontFamily = "Jakarta",
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            MinimumHeightRequest = 50,
            FontSize = 15
        };

        button.Clicked += async (_, _) => await InvokeAsync(button, action);
        return button;
    }

    public static View Field(string title, View input) => Stack(
        Text(title, 14, bold: true),
        new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#C2C6D3"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(10, 0),
            Content = input
        });

    public static Entry Entry(string placeholder, int max = 150) => new()
    {
        Placeholder = placeholder,
        MaxLength = max,
        TextColor = Ink,
        PlaceholderColor = Muted,
        BackgroundColor = Colors.White,
        MinimumHeightRequest = 52,
        FontSize = 16,
        FontFamily = "Jakarta"
    };

    public static Label Section(string text) => Text(text, 18, bold: true);

    public static string Required(string? value, int minimumLength, string label)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < minimumLength)
        {
            throw new InvalidOperationException(
                $"{label} cần có ít nhất {minimumLength} ký tự.");
        }

        return value.Trim();
    }

    public static Border Pill(
        string text,
        Color? background = null,
        Color? foreground = null) => new()
        {
            StrokeThickness = 0,
            BackgroundColor = background ?? Soft,
            Padding = new Thickness(10, 5),
            StrokeShape = new RoundRectangle { CornerRadius = 30 },
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Content = Text(text, 12, foreground ?? Primary, true)
        };

    public static Border Hero(params View[] children)
    {
        var card = Card(children);
        card.Padding = 18;
        card.StrokeThickness = 0;
        card.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            [
                new GradientStop(Primary, 0),
                new GradientStop(Color.FromArgb("#1E56A0"), 1)
            ]
        };
        card.Shadow = new Shadow
        {
            Brush = Primary,
            Opacity = .15f,
            Radius = 8,
            Offset = new Point(0, 3)
        };
        return card;
    }

    private static async Task InvokeAsync(View view, Func<Task> action)
    {
        if (!view.IsEnabled)
        {
            return;
        }

        view.IsEnabled = false;
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            var page = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (page is not null)
            {
                await page.DisplayAlert("EzCondo", exception.Message, "Đóng");
            }
        }
        finally
        {
            view.IsEnabled = true;
        }
    }
}
