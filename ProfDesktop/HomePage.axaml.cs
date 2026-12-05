using Avalonia.Controls;

namespace ProfDesktop;

public partial class HomePage : UserControl
{
    public HomePage()
    {
        InitializeComponent();
        int newCount = 5;
        BarNew.Width = newCount * 30;
        CountNew.Text = newCount.ToString();

        int inProgressCount = 8;
        BarInProgress.Width = inProgressCount * 30;
        CountInProgress.Text = inProgressCount.ToString();
        
        int DoneCount = 10;
        BarDone.Width = DoneCount * 30;
        CountDone.Text = DoneCount.ToString();
    }
}