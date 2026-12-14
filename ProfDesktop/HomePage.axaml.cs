using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace ProfDesktop;

public partial class HomePage : UserControl
{
    public HomePage()
    {
        InitializeComponent();
        LoadOrders();
        LoadEquipment();
        LoadUpcoming();
    }

    private async void LoadOrders()
    {
        try
        {
            var response = await Api.Client.GetAsync("api/WorkOrder");
            var result = await response.Content.ReadFromJsonAsync<OrderResponse>();
            if (result?.Data == null) return;

            int active = result.Data.Count(o => o.Status == "в работе" || o.Status == "назначена" || o.Status == "ожидает материалов");
            ActiveCount.Text = active.ToString();
            
            int overdue = result.Data.Count(o =>
                (o.Status == "в работе" || o.Status == "назначена" || o.Status == "ожидает материалов")
                && o.PlannedDateEnd < DateTime.Now);
            OverdueText.Text = overdue > 0 ? "из них просрочено: " + overdue : "";
            
            var today = DateTime.Today;
            int createdToday = result.Data.Count(o => o.DateCreate.Date == today);
            double? current = AverageDays(result.Data, DateTime.Today);
            double? previous = AverageDays(result.Data, DateTime.Today.AddMonths(-1));

            AvgTime.Text = current != null ? current.Value.ToString("0.0") + " дн." : "—";

            if (current != null && previous != null)
            {
                if (current < previous)
                {
                    TrendText.Text = "▼ быстрее, чем в прошлом месяце";
                    TrendText.Foreground = Brushes.Green;
                }
                else if (current > previous)
                {
                    TrendText.Text = "▲ медленнее, чем в прошлом месяце";
                    TrendText.Foreground = Brushes.Red;
                }
                else
                {
                    TrendText.Text = "▬ без изменений";
                    TrendText.Foreground = Brushes.Gray;
                }
            }
            else
            {
                TrendText.Text = "";
            }
            
            CreatedTodayText.Text = "создано сегодня: " + createdToday;

            OrdersList.ItemsSource = result.Data
                .Where(o => o.Status == "в работе" || o.Status == "назначена" || o.Status == "ожидает материалов")
                .Take(10)
                .ToList();
        }
        catch (Exception ex)
        {
            Logger.Error("Загрузка заявок", ex);
            ErrorText.Text = "Не удалось загрузить данные: " + ex.Message;
        }
    }

    private async void LoadEquipment()
    {
        try
        {
            var response = await Api.Client.GetAsync("api/Equipments");
            var result = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
            if (result?.Data == null) return;

            int total = result.Data.Count;
            int repair = result.Data.Count(e => e.Status == "в ремонте");
            EquipmentCount.Text = total + " / " + repair;
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Не удалось загрузить данные: " + ex.Message;
        }
        
    }
    
    private void OnDetailsClick(object? sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is OrderDto order)
            OpenOrder(order);
    }

    private void OnRowPressed(object? sender, PointerPressedEventArgs e)
    {
        
        if (e.Source is Visual v && v.FindAncestorOfType<Button>(true) != null) return;
        if ((sender as Control)?.DataContext is OrderDto order)
            OpenOrder(order);
    }

    private async void OpenOrder(OrderDto order)
    {
        var window = new OrderCardWindow(order);
        if (TopLevel.GetTopLevel(this) is Window owner)
            await window.ShowDialog(owner);
        else
            window.Show();
    }
    
    private async void LoadUpcoming()
    {
        try
        {
            var response = await Api.Client.GetAsync("api/PlanScedule/upcoming");
            var result = await response.Content.ReadFromJsonAsync<ScheduleResponse>();
            var overdueResponse = await Api.Client.GetAsync("api/PlanScedule/overdue");
            var overdue = await overdueResponse.Content.ReadFromJsonAsync<ScheduleResponse>();
            var list = new List<ScheduleDto>();
            list.AddRange(overdue?.Data ?? new List<ScheduleDto>());
            list.AddRange(result?.Data ?? new List<ScheduleDto>());

            UpcomingList.ItemsSource = list.Take(7).ToList();
            
            var today = DateOnly.FromDateTime(DateTime.Today);
            TodayCount.Text = list.Count(s => s.PlanDate == today).ToString();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Не удалось загрузить данные: " + ex.Message;
        }
        
    }

    private void OnRefreshClicked(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LoadAll();
        UpdatedText.Text = "Обновлено: " + DateTime.Now.ToString("HH:mm:ss");
    }

    private DispatcherTimer? _timer;

    private void StartTimer()
    {
        _timer = new DispatcherTimer{ Interval = TimeSpan.FromSeconds(60)};
        DetachedFromVisualTree += (s, e) => _timer?.Stop();
        _timer.Tick += (s,e) => LoadAll();
        _timer.Start();
    }
    
    public void LoadAll()
    {
        ErrorText.Text = "";
        LoadOrders();
        LoadEquipment();
        LoadUpcoming();
    }
    
    private static double? AverageDays(List<OrderDto> orders, DateTime month)
    {
        var closed = orders
            .Where(o => o.Status == "закрыта" && o.FactDateEnd != null
                                              && o.FactDateEnd.Value.Month == month.Month
                                              && o.FactDateEnd.Value.Year == month.Year)
            .ToList();

        if (!closed.Any()) return null;
        return closed.Average(o => (o.FactDateEnd!.Value - o.DateCreate).TotalDays);
    }
    
}   // <- здесь класс HomePage заканчивается

public class OrderResponse
{
    public bool Success { get; set; }
    public List<OrderDto>? Data { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Status { get; set; } = "";
    public string EquipmentName { get; set; } = "";
    public string Priority { get; set; } = "";
    public string? RepairCrewName { get; set; }
    public DateTime? PlannedDateStart { get; set; }
    
    public IBrush PriorityBrush => Priority switch
    {
        "критический" => Brushes.Red,
        "высокий" => Brushes.Orange,
        "средний" => Brushes.Yellow,
        _ => Brushes.LimeGreen
    };
    
    public IBrush StatusBrush => Status switch
    {
        "в работе" => Brushes.Blue,
        "назначена" => Brushes.Cyan,
        "ожидает материалы" => Brushes.Orange,
        _ => Brushes.LimeGreen
    };
    
    public DateTime DateCreate { get; set; }
    public DateTime? PlannedDateEnd { get; set; }
    public DateTime? FactDateEnd { get; set; }
    
    public string Type { get; set; } = "";
    public string Description { get; set; } = "";
    
    
    
}



public class EquipmentResponse
{
    public bool Success { get; set; }
    public List<EquipmentDto>? Data { get; set; }
}



public class EquipmentDto
{
    public int Id { get; set; }

    [JsonPropertyName("inventoreNumber")]
    public string InventoryNumber { get; set; } = "";

    public string Name { get; set; } = "";
    public string? Model { get; set; }
    public string Status { get; set; } = "";
    
    
    public int? WorkshopId { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public DateOnly? AtWorkDate { get; set; }
    

    public bool CanEdit => Status != "выведено из эксплуатации";

    public DateOnly? CommisioningDate { get; set; }

    public IBrush StatusBrush => Status switch
    {
        "в работе"  => Brushes.Green,
        "в ремонте" => Brushes.Gold,
        "в простое" => Brushes.Orange,
        _           => Brushes.Gray
    };
}

public class ScheduleResponse
{
    public bool Success { get; set; }
    public List<ScheduleDto>? Data { get; set; }
}

public class ScheduleDto
{
    public int Id { get; set; }
    public string? EquipmentName { get; set; }
    public string? TypeMaintenanceName { get; set; }
    public DateOnly PlanDate { get; set; }
    public string Status { get; set; } = "";
    
    public bool IsOverdue => PlanDate < DateOnly.FromDateTime(DateTime.Today);
    public IBrush RowBrush => IsOverdue ? Brushes.Red : Brushes.Black;
}