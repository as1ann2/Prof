using System.Net.Http;
using System.Net.Http.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ProfDesktop;

namespace ToirProf.Desktop;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private static readonly HttpClient client = new HttpClient
    {
        BaseAddress = new System.Uri("http://localhost:5056/")
    };
    
    
    private async void OnLoginClick(object? sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";

        string email = EmailBox.Text?.Trim() ?? "";
        string password = PasswordBox.Text ?? "";

        if (string.IsNullOrWhiteSpace(email))
        {
            ErrorText.Text = "Введите e-mail";
            return;
        }

        if (!email.Contains("@") || !email.Contains("."))
        {
            ErrorText.Text = "Некорректный формат e-mail";
            return;
        }

        if (password == "")
        {
            ErrorText.Text = "Введите пароль";
            return;
        }

        SetBusy(true);

        try
        {
            var response = await client.PostAsJsonAsync("auth/login", new { Email = email, Password = password });
            int code = (int)response.StatusCode;

            if (code == 401)
            {
                ErrorText.Text = "Неверный email или пароль";
                return;
            }

            if (code >= 500)
            {
                ErrorText.Text = "Сервер временно недоступен. Попробуйте позже";
                return;
            }

            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (result == null || !result.Success || result.Data == null)
            {
                ErrorText.Text = "Ошибка соединения с сервером. Проверьте доступность сети";
                return;
            }

            Session.Token = result.Data.Token;
            Api.ApplyToken();
            
            if (RememberBox.IsChecked == true)
                TokenStorage.Save(Session.Token);
            else
            {
                TokenStorage.Delete();
            }

            var main = new MainWindow();
            main.Show();
            Close();
        }
        catch (HttpRequestException)
        {
            ErrorText.Text = "Ошибка соединения с сервером. Проверьте доступность сети";
        }
        catch (System.Text.Json.JsonException)
        {
            ErrorText.Text = "Ошибка соединения с сервером. Проверьте доступность сети";
        }
        finally
        {
            SetBusy(false);
        }
    }
    
    private void OnShowPasswordClick(object? sender, RoutedEventArgs e)
    {
        PasswordBox.RevealPassword = !PasswordBox.RevealPassword;
        ShowPassBtn.Content = PasswordBox.RevealPassword ? "Скрыть" : "Показать";
    }

    private async void OnRecoverClick(object? sender, RoutedEventArgs e)
    {
        var window = new MessageWindow();
        await window.ShowDialog(this);
    }
    
    private void SetBusy(bool busy)
    {
        EmailBox.IsEnabled = !busy;
        PasswordBox.IsEnabled = !busy;
        ShowPassBtn.IsEnabled = !busy;
        RememberBox.IsEnabled = !busy;
        LoginBtn.IsEnabled = !busy;
        Loader.IsVisible = busy;
        LoginBtn.Content = busy ? "Вход..." : "Войти";
    }
}

public class LoginResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public LoginData? Data { get; set; }
}

public class LoginData
{
    public string Token { get; set; } = "";
}