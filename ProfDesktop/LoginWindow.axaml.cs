using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using ProfDesktop;

namespace ToirProf.Desktop;

public partial class LoginWindow : Window
{
    private const string TokenFile = "token.txt";

    // Укажите ваш реальный адрес и порт запущенного API (например, http://localhost:5000/ или https://localhost:7123/)
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri("http://localhost:5056/"),
        Timeout = TimeSpan.FromSeconds(10)
    };

    public LoginWindow()
    {
        InitializeComponent();
        Opened += async (_, _) => await TryAutoLoginAsync();
    }

    private async Task TryAutoLoginAsync()
    {
        if (!File.Exists(TokenFile)) return;

        var token = (await File.ReadAllTextAsync(TokenFile)).Trim();
        if (string.IsNullOrEmpty(token)) return;

        var user = ParseUserFromJwt(token);
        if (user is not null && !IsTokenExpired(token))
        {
            OpenMain(token, user);
        }
        else
        {
            File.Delete(TokenFile);
        }
    }

    private void OnTogglePasswordClick(object? sender, RoutedEventArgs e)
    {
        PasswordBox.PasswordChar = PasswordBox.PasswordChar == '•' ? '\0' : '•';
    }

    private async void OnForgotPasswordClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = "Восстановление пароля",
            Width = 350,
            Height = 150,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        var closeBtn = new Button { Content = "Закрыть", HorizontalAlignment = HorizontalAlignment.Right };
        closeBtn.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 15,
            Children =
            {
                new TextBlock
                {
                    Text = "Для восстановления пароля обратитесь к администратору системы",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                closeBtn
            }
        };

        await dialog.ShowDialog(this);
    }

    private async void OnLoginClick(object? sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var email = EmailBox.Text?.Trim() ?? "";
        var password = PasswordBox.Text ?? "";

        bool isValidLogin = !string.IsNullOrWhiteSpace(email) &&
                            !email.Contains(' ') &&
                            (!email.Contains('@') || Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));

        if (!isValidLogin)
        {
            ErrorText.Text = "Введите корректный email";
            return;
        }

        if (password.Length < 8)
        {
            ErrorText.Text = "Пароль должен быть не менее 8 символов";
            return;
        }

        SetLoading(true);
        try
        {
            var response = await Http.PostAsJsonAsync("auth/login", new { email, password });

            if (!response.IsSuccessStatusCode)
            {
                ErrorText.Text = response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Неверный email или пароль",
                    HttpStatusCode.InternalServerError => "Сервер временно недоступен. Попробуйте позже",
                    _ => "Ошибка соединения с сервером. Проверьте доступность сети"
                };
                return;
            }

            var raw = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(raw);
            var token = ExtractToken(doc.RootElement);

            if (string.IsNullOrWhiteSpace(token))
            {
                ErrorText.Text = "Ошибка соединения с сервером. Проверьте доступность сети";
                return;
            }

            var user = ParseUserFromJwt(token) ?? new UserSessionInfo(email, email, "", "");

            if (RememberCheck.IsChecked == true)
            {
                await File.WriteAllTextAsync(TokenFile, token);
            }

            OpenMain(token, user);
        }
        catch
        {
            ErrorText.Text = "Ошибка соединения с сервером. Проверьте доступность сети";
        }
        finally
        {
            SetLoading(false);
        }
    }

    private static string? ExtractToken(JsonElement root)
    {
        if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
        {
            if (data.TryGetProperty("token", out var t) && t.ValueKind == JsonValueKind.String)
                return t.GetString();
        }
        if (root.TryGetProperty("token", out var rootToken) && rootToken.ValueKind == JsonValueKind.String)
            return rootToken.GetString();

        return null;
    }

    private static bool IsTokenExpired(string token)
    {
        var root = DecodeJwtPayload(token);
        if (root is null) return true;

        if (root.Value.TryGetProperty("exp", out var expProp) && expProp.TryGetInt64(out var expUnix))
        {
            return DateTimeOffset.FromUnixTimeSeconds(expUnix) <= DateTimeOffset.UtcNow;
        }

        return false;
    }

    private static UserSessionInfo? ParseUserFromJwt(string token)
    {
        var root = DecodeJwtPayload(token);
        if (root is null) return null;

        string? GetClaim(params string[] keys)
        {
            foreach (var prop in root.Value.EnumerateObject())
            {
                if (keys.Any(k => string.Equals(prop.Name, k, StringComparison.OrdinalIgnoreCase) ||
                                 prop.Name.EndsWith("/" + k, StringComparison.OrdinalIgnoreCase)))
                {
                    return prop.Value.ToString();
                }
            }
            return null;
        }

        var email = GetClaim("email", "emailaddress") ?? "";
        var lastName = GetClaim("lastName", "family_name", "surname");
        var firstName = GetClaim("firstName", "given_name");
        var middleName = GetClaim("middleName");
        var assembledFio = string.Join(" ", new[] { lastName, firstName, middleName }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var fullName = !string.IsNullOrWhiteSpace(assembledFio)
            ? assembledFio
            : (GetClaim("name", "fullName", "fio", "unique_name") ?? email);

        var role = GetClaim("role") ?? "";
        var workshop = GetClaim("workshop", "workshopName", "workshopId", "department") ?? "";

        return new UserSessionInfo(email, fullName, role, workshop);
    }

    private static JsonElement? DecodeJwtPayload(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length < 2) return null;

            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');

            var bytes = Convert.FromBase64String(base64);
            using var doc = JsonDocument.Parse(bytes);
            return doc.RootElement.Clone();
        }
        catch
        {
            return null;
        }
    }

    private void OpenMain(string token, UserSessionInfo user)
    {
        new MainWindow().Show();
        Close();
    }

    private void SetLoading(bool isLoading)
    {
        EmailBox.IsEnabled = !isLoading;
        PasswordBox.IsEnabled = !isLoading;
        ToggleBtn.IsEnabled = !isLoading;
        RememberCheck.IsEnabled = !isLoading;
        LoginBtn.IsEnabled = !isLoading;
        Loader.IsVisible = isLoading;
    }

    public record UserSessionInfo(string Email, string FullName, string Role, string Workshop);
}