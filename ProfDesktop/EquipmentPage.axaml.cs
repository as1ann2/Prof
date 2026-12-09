using System;
using System.Linq;
using System.Net.Http.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ProfDesktop;

public partial class EquipmentPage : UserControl
{
    private bool _ready;

    public EquipmentPage()
    {
        InitializeComponent();
        _ready = true;
        LoadData();
    }

    private async void LoadData()
    {
        try
        {
            var parts = new System.Collections.Generic.List<string>();

            string status = (StatusBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "все";
            if (status != "все")
                parts.Add("status=" + Uri.EscapeDataString(status));

            if (!string.IsNullOrWhiteSpace(SearchBox.Text))
                parts.Add("search=" + Uri.EscapeDataString(SearchBox.Text.Trim()));

            if (!string.IsNullOrWhiteSpace(ModelBox.Text))
                parts.Add("model=" + Uri.EscapeDataString(ModelBox.Text.Trim()));

            string url = "api/Equipments";
            if (parts.Count > 0)
                url += "?" + string.Join("&", parts);

            var response = await Api.Client.GetAsync(url);
            var result = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
            if (result?.Data == null) return;

            EquipmentList.ItemsSource = result.Data;
            ErrorText.Text = "";
        }
        catch (Exception ex)
        {
            Logger.Error("Загрузка оборудования", ex);
            ErrorText.Text = "Не удалось загрузить данные: " + ex.Message;
        }
    }

    private void OnFilterChanged(object? sender, TextChangedEventArgs e)
    {
        if (_ready) LoadData();
    }

    private void OnStatusChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready) LoadData();
    }

    private void OnResetClick(object? sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        ModelBox.Text = ""; 
        StatusBox.SelectedIndex = 0;
    }
}