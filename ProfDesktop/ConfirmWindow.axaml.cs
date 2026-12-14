using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ProfDesktop;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow(string message)
    {
        InitializeComponent();
        MessageText.Text = message;
    }

    private void OnOkClick(object? sender, RoutedEventArgs e) => Close(true);
    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);

    public static async Task<bool> Ask(Window owner, string message)
    {
        var window = new ConfirmWindow(message);
        return await window.ShowDialog<bool>(owner);
    }
}