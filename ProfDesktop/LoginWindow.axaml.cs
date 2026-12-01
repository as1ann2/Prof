
using Avalonia.Controls;
using Avalonia.Interactivity;
using System.Net.Http;
using System.Net.Http.Json;
using ProfDesktop;

namespace ToirProf.Desktop;

public partial class LoginWindow : Window
{
    private bool passwordVisible = false;

    private readonly HttpClient client = new HttpClient
    {
        BaseAddress = new System.Uri("https://localhost:7001/")
    };

    public LoginWindow()
    {
        InitializeComponent();
    }

    private void OnTogglePasswordClick(object? sender, RoutedEventArgs e)
    {
        passwordVisible = !passwordVisible;
        PasswordBox.PasswordChar = passwordVisible ? '\0' : '•';
    }

    private async void OnLoginClick(object? sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";

        try
        {
            LoginBtn.IsEnabled = false;
            Loader.IsVisible = true;

            var response = await client.PostAsJsonAsync(
                "api/User/login",
                new
                {
                    Email = EmailBox.Text,
                    Password = PasswordBox.Text
                });

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

                string token = result?.Token ?? "";

                MainWindow main = new MainWindow();
                main.Show();
                Close();
            }
            else
            {
                ErrorText.Text = "Неверный email или пароль!";
            }
        }
        catch
        {
            ErrorText.Text = "Не удалось подключиться к серверу!";
        }
        finally
        {
            LoginBtn.IsEnabled = true;
            Loader.IsVisible = false;
        }
    }

    private void OnForgotPasswordClick(object? sender, RoutedEventArgs e)
    {
        ErrorText.Text = "Обратитесь к администратору.";
    }
}

public class LoginResponse
{
    public string Token { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
}
