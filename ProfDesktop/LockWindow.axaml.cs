using System.Net.Http.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ToirProf.Desktop;

namespace ProfDesktop;

public partial class LockWindow : Window
{
    private readonly string _email;
    private bool _unlocked;

    public LockWindow(string email)
    {
        InitializeComponent();
        _email = email;

        // пока не разблокировано, закрыть окно нельзя
        Closing += (s, e) => { if (!_unlocked) e.Cancel = true; };
    }

    private async void OnUnlockClick(object? sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        UnlockBtn.IsEnabled = false;

        try
        {
            var response = await Api.Client.PostAsJsonAsync("auth/login",
                new { Email = _email, Password = PasswordBox.Text ?? "" });

            if (response.IsSuccessStatusCode)
            {
                _unlocked = true;
                Close();
            }
            else
            {
                ErrorText.Text = "Неверный пароль";
            }
        }
        catch (System.Exception)
        {
            ErrorText.Text = "Ошибка соединения с сервером. Проверьте доступность сети";
        }
        finally
        {
            UnlockBtn.IsEnabled = true;
        }
    }
}