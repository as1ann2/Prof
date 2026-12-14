using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ToirProf.Desktop;

namespace ProfDesktop;

public partial class EquipmentFormWindow : Window
{
    public EquipmentFormWindow()
    {
        InitializeComponent();
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
    private async void OnSaveClick(object? sender, RoutedEventArgs e)
{
    string inv = InvBox.Text?.Trim() ?? "";
    string name = NameBox.Text?.Trim() ?? "";
    string model = ModelBox.Text?.Trim() ?? "";
    string serial = SerialBox.Text?.Trim() ?? "";
    string maker = ManufacturerBox.Text?.Trim() ?? "";

    if (inv == "" || name == "" || model == "" || maker == "")
    {
        FormError.Text = "Заполните обязательные поля (отмечены *)";
        return;
    }
    if (CommissionPicker.SelectedDate == null || AtWorkPicker.SelectedDate == null)
    {
        FormError.Text = "Укажите обе даты";
        return;
    }

    var d1 = DateOnly.FromDateTime(CommissionPicker.SelectedDate.Value.DateTime);
    var d2 = DateOnly.FromDateTime(AtWorkPicker.SelectedDate.Value.DateTime);
    if (d2 <= d1)      
    {
        FormError.Text = "Дата ввода в работу должна быть позже даты ввода в эксплуатацию";
        return;
    }

    var body = new
    {
        InventoryNumber = inv,
        Name = name,
        Model = model,
        SerialNumber = serial == "" ? null : serial,
        Manufacturer = maker,
        CommisioningDate = d1,
        AtWorkDate = d2,
        WorkshopId = GetWorkshopId()
    };

    SaveButton.IsEnabled = false;
    FormError.Text = "";
    try
    {
        HttpResponseMessage response;
        if (_editId == null)
        {
            response = await Api.Client.PostAsJsonAsync("api/Equipments", body);
        }
        else
        {
            var bodyEdit = new
            {
                Name = name,
                Model = model,
                SerialNumber = serial == "" ? null : serial,
                Manufacturer = maker,
                WorkshopId = _workshopId,
                CommisioningDate = d1,
                AtWorkDate = d2
            };
            response = await Api.Client.PutAsJsonAsync("api/Equipments/" + _editId, bodyEdit);
        }

        if (response.IsSuccessStatusCode)
        {
            Close(true);
            return;
        }
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            FormError.Text = "Нет прав на это действие";
            return;
        }

        string text = await response.Content.ReadAsStringAsync();
        string? message = null;
        if (text != "")
        {
            try
            {
                message = JsonSerializer.Deserialize<ApiMessage>(text,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))?.Message;
            }
            catch { }
        }
        FormError.Text = message ?? "Ошибка сервера (код " + (int)response.StatusCode + ")";
    }
    catch (Exception ex)
    {
        Logger.Error("Добавление оборудования", ex);
        FormError.Text = "Не удалось сохранить: " + ex.Message;
    }
    finally
    {
        SaveButton.IsEnabled = true;
    }
}

private static int? GetWorkshopId()
{
    var jwt = new JwtSecurityTokenHandler().ReadJwtToken(Session.Token);
    string value = jwt.Claims.FirstOrDefault(c => c.Type == "WorkshopId")?.Value ?? "";
    return int.TryParse(value, out int id) ? id : null;
}

private int? _editId;
private int? _workshopId;

public EquipmentFormWindow(EquipmentDto item) : this()
{
    _editId = item.Id;
    _workshopId = item.WorkshopId;
    Title = "Изменить оборудование";

    InvBox.Text = item.InventoryNumber;
    InvBox.IsReadOnly = true;            
    NameBox.Text = item.Name;
    ModelBox.Text = item.Model;
    SerialBox.Text = item.SerialNumber;
    ManufacturerBox.Text = item.Manufacturer;

    if (item.CommisioningDate != null)
        CommissionPicker.SelectedDate = new DateTimeOffset(item.CommisioningDate.Value.ToDateTime(TimeOnly.MinValue));
    if (item.AtWorkDate != null)
        AtWorkPicker.SelectedDate = new DateTimeOffset(item.AtWorkDate.Value.ToDateTime(TimeOnly.MinValue));
}
    
    
}
public class ApiMessage
{
    public bool Success { get; set; }
    public string? Message { get; set; }
}