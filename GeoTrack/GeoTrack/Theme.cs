using Microsoft.Maui.Controls.Shapes;

namespace GeoTrack;

/// <summary>Colours and small building blocks shared by the pages. Supports light and dark mode.</summary>
static class Theme
{
    public static readonly Color Accent = Color.FromArgb("#0F8A63");
    public static readonly Color Danger = Color.FromArgb("#C8372D");

    static readonly Color Text = Color.FromArgb("#17211D"), TextDark = Color.FromArgb("#F2F5F3");
    static readonly Color Muted = Color.FromArgb("#5C6963"), MutedDark = Color.FromArgb("#A9B5AF");
    static readonly Color Card = Colors.White, CardDark = Color.FromArgb("#1E2623");
    static readonly Color Page = Color.FromArgb("#F2F5F3"), PageDark = Color.FromArgb("#101513");

    public static Label Heading(double size = 17)
    {
        var label = new Label { FontSize = size, FontAttributes = FontAttributes.Bold };
        label.SetAppThemeColor(Label.TextColorProperty, Text, TextDark);
        return label;
    }

    public static Label Detail(double size = 14)
    {
        var label = new Label { FontSize = size };
        label.SetAppThemeColor(Label.TextColorProperty, Muted, MutedDark);
        return label;
    }

    public static Button Button(string text, Color color) => new()
    {
        Text = text,
        BackgroundColor = color,
        TextColor = Colors.White,
        FontAttributes = FontAttributes.Bold,
        CornerRadius = 12,
        MinimumHeightRequest = 48
    };

    public static Border CardAround(View content, double radius = 14)
    {
        var card = new Border
        {
            Content = content,
            Padding = 16,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = radius }
        };
        card.SetAppThemeColor(VisualElement.BackgroundColorProperty, Card, CardDark);
        return card;
    }

    public static void ApplyBackground(ContentPage page) =>
        page.SetAppThemeColor(VisualElement.BackgroundColorProperty, Page, PageDark);

    /// <summary>A scrolling list of cards, each with a title and one line of detail.</summary>
    public static CollectionView CardList(string titlePath, string detailPath, string emptyText)
    {
        var empty = Detail(16);
        empty.Text = emptyText;
        empty.HorizontalTextAlignment = TextAlignment.Center;
        empty.Margin = new Thickness(32, 80);

        return new CollectionView
        {
            SelectionMode = SelectionMode.Single,
            EmptyView = empty,
            ItemTemplate = new DataTemplate(() =>
            {
                var title = Heading();
                title.SetBinding(Label.TextProperty, titlePath);
                var detail = Detail();
                detail.SetBinding(Label.TextProperty, detailPath);
                var card = CardAround(new VerticalStackLayout { Spacing = 4, Children = { title, detail } });
                // The outer grid provides the gap between cards.
                return new Grid { Padding = new Thickness(16, 6), Children = { card } };
            })
        };
    }
}
