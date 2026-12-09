using System;
using System.IdentityModel.Tokens.Jwt;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ToirProf.Desktop;

namespace ProfDesktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string? saved = TokenStorage.Load();
            if (saved != null && IsTokenValid(saved))
            {
                Session.Token = saved;
                Api.ApplyToken();
                desktop.MainWindow = new MainWindow();
            }
            else
            {
                TokenStorage.Delete();
                desktop.MainWindow = new LoginWindow();
            }
        }
        Avalonia.Threading.Dispatcher.UIThread.UnhandledException += (s, e) =>
        {
            Logger.Error("Необработанная ошибка", e.Exception);
            e.Handled = true;
        };
        
        base.OnFrameworkInitializationCompleted();
    }

    private static bool IsTokenValid(string token)
    {
        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            return jwt.ValidTo > DateTime.UtcNow;
        }
        catch
        {
            return false;
        }
    }
}