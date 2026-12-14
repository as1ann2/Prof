using System;
using System.Collections.Generic;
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
    
    private List<EquipmentDto> _items = new();
    private string _sortBy = "InventoryNumber";
    private bool _desc = false;
    private int _page = 0;
    private int _pageSize = 25;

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
            if (!response.IsSuccessStatusCode)
            {
                ErrorText.Text = "Не удалось загрузить данные (код " + (int)response.StatusCode + ")";
                return;
            }
            var result = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
            if (result?.Data == null) return;

            _items = result.Data;
            ApplySort();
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
        _ready = false;
        SearchBox.Text = "";
        ModelBox.Text = ""; 
        StatusBox.SelectedIndex = 0;
        _ready = true;
        LoadData();
    }

    private async void OnEditClick(object? sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is not EquipmentDto item) return;
        if (TopLevel.GetTopLevel(this) is not Window owner) return;

        var form = new EquipmentFormWindow(item);
        bool saved = await form.ShowDialog<bool>(owner);
        if (saved) LoadData();
    }

    private void OnHistoryClick(object? sender, RoutedEventArgs e) { }
    
    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is not EquipmentDto item) return;
        if (TopLevel.GetTopLevel(this) is not Window owner) return;

        bool ok = await ConfirmWindow.Ask(owner,
            "Вы действительно хотите удалить оборудование? Это действие необратимо");
        if (!ok) return;

        try
        {
            var response = await Api.Client.DeleteAsync($"api/Equipments/{item.Id}");
            int code = (int)response.StatusCode;

            if (code == 409)
            {
                ErrorText.Text = "Оборудование нельзя удалить, так как у него есть связанные заявки";
                return;
            }

            if (!response.IsSuccessStatusCode)
            {
                ErrorText.Text = "Не удалось удалить оборудование (код " + code + ")";
                return;
            }

            ErrorText.Text = "";
            LoadData();
        }
        catch (Exception ex)
        {
            Logger.Error("Удаление оборудования", ex);
            ErrorText.Text = "Не удалось удалить: " + ex.Message;
        }
    }

    private void ApplySort()
    {
        IEnumerable<EquipmentDto> sorted = _sortBy switch
        {
            "InventoryNumber" => _items.OrderBy(x => x.InventoryNumber),
            "Name" => _items.OrderBy(x => x.Name),
            "Model" => _items.OrderBy(x => x.Model),
            "Status" => _items.OrderBy(x => x.Status),
            "CommisioningDate" => _items.OrderBy(x => x.CommisioningDate),
            _ => _items
        };
        if (_desc) sorted = sorted.OrderByDescending(x => x.CommisioningDate);
        var list = sorted.ToList();
        int totalPages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)_pageSize));
        if (_page >= totalPages) _page = totalPages - 1;

        EquipmentList.ItemsSource = list.Skip(_page * _pageSize).Take(_pageSize).ToList();

        PageInfo.Text = $"Страница {_page + 1} из {totalPages} · всего {list.Count}";
        PrevButton.IsEnabled = _page > 0;
        NextButton.IsEnabled = _page < totalPages - 1;
    }
    
    private void OnPageSizeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_ready) return;
        _pageSize = int.Parse(((ComboBoxItem)PageSizeBox.SelectedItem!).Content!.ToString()!);
        _page = 0;
        ApplySort();
    }

    private void OnPrevClick(object? sender, RoutedEventArgs e) { _page--; ApplySort(); }
    private void OnNextClick(object? sender, RoutedEventArgs e) { _page++; ApplySort(); }

    private void OnSortClick(object? sender, RoutedEventArgs e)
    {
        string field = (sender as Button)?.Tag?.ToString() ?? "";
        if (field == "") return;
        
        if(field == _sortBy) _desc = !_desc;
        else {_sortBy = field; _desc = false;}
        
        ApplySort();
    }

    private async void OnAddClick(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window owner) return;

        var form = new EquipmentFormWindow();
        bool saved = await form.ShowDialog<bool>(owner);
        if (saved) LoadData();
    }
    
    
}
 