using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace ServerFileProgram.Client.Views;

public sealed partial class MessageBoxWindow : Window
{
    private readonly TextBlock _messageText;
    private readonly Button _cancelButton;

    public MessageBoxWindow(string title, string message, bool confirmation)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        InitializeComponent();
        Title = title;
        _messageText = this.FindControl<TextBlock>("MessageText")
            ?? throw new InvalidOperationException();
        _cancelButton = this.FindControl<Button>("CancelButton")
            ?? throw new InvalidOperationException();
        _messageText.Text = message;
        _cancelButton.IsVisible = confirmation;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public static async Task ShowAsync(
        Window? owner,
        string title,
        string message)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        MessageBoxWindow window = new(title, message, false);

        if (owner is not null)
        {
            await window.ShowDialog<bool>(owner);
        }
        else
        {
            window.Show();
        }
    }

    public static async Task<bool> ShowConfirmationAsync(
        Window? owner,
        string title,
        string message)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);

        if (owner is null)
        {
            return false;
        }

        MessageBoxWindow window = new(title, message, true);
        return await window.ShowDialog<bool>(owner);
    }

    private void OkClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close(true);
    }

    private void CancelClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close(false);
    }
}
