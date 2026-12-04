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

        ErrorText.Text = $"Данные в порядке: {email}";
        
        LoginBtn.IsEnabled = false;
        Loader.IsVisible = true;

        try
        {
            var response = await client.PostAsJsonAsync("auth/login",
                new { Email = email, Password = password });

            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (result == null || !result.Success || result.Data == null)
            {
                ErrorText.Text = result?.Message ?? "Неверный e-mail или пароль";
                return;
            }

            ErrorText.Text = "Вход выполнен!";
            Session.Token = result.Data.Token;
            var main = new MainWindow();
            main.Show();
            Close();
        }
        catch (HttpRequestException)
        {
            ErrorText.Text = "Не удалось подключиться к серверу. Запустите API!";
        }
        catch (System.Text.Json.JsonException)
        {
            ErrorText.Text = "Неверный e-mail или пароль";
        }
        finally
        {
            LoginBtn.IsEnabled = true;
            Loader.IsVisible = false;
        }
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
    public string Token { get; set; }
}