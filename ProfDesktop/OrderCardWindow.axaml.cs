using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ProfDesktop;

public partial class OrderCardWindow : Window
{
    public OrderCardWindow(OrderDto order)
    {
        InitializeComponent();

        NumberText.Text = "Заявка " + order.Number;
        EquipmentText.Text = "Оборудование: " + order.EquipmentName;
        TypeText.Text = "Тип: " + order.Type;
        PriorityText.Text = "Приоритет: " + order.Priority;
        StatusText.Text = "Статус: " + order.Status;
        CrewText.Text = "Бригада: " + (order.RepairCrewName ?? "не назначена");
        DescriptionText.Text = "Описание: " + order.Description;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}