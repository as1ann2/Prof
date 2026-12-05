using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ToirProf.Desktop;

namespace ProfDesktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(Session.Token);

        string name = GetClaim(jwt, ClaimTypes.Name);
        string surname = GetClaim(jwt, ClaimTypes.Surname);
        string role = GetClaim(jwt, ClaimTypes.Role);
        string workshop = GetClaim(jwt, "WorkshopId");

        UserNameText.Text = surname + " " + name;
        UserRoleText.Text = role + " Цех №" + workshop;
        
        string initials = "";
        if (surname.Length > 0) initials += surname[0];
        if (name.Length > 0) initials += name[0];
        AvatarText.Text = initials.ToUpper();
    }

    private static string GetClaim(JwtSecurityToken jwt, string type)
        {
            var claim = jwt.Claims.FirstOrDefault(c => c.Type == type);
            return claim?.Value ?? "";
        }
    private void OnLogoutClick(object? sender, RoutedEventArgs e)
    {
        Session.Token = "";
        new LoginWindow().Show();
        Close();
    }

    private void OnMenuChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (Breadcrumbs == null ||  PageTitle == null || PageHost == null) return;

        if (MenuList.SelectedItem is ListBoxItem item)
        {
            string name = item.Content?.ToString() ?? "";
            Breadcrumbs.Text = "ТОиР-Проф / " + name;
            PageTitle.Text = name;

            Control page = name switch
            {
                "Главная" => new HomePage(),
                _ => new TextBlock { Text = "Раздел в разработке", Foreground = Brushes.Gray }
            };
            PageHost.Content = page;
        }
    }
}