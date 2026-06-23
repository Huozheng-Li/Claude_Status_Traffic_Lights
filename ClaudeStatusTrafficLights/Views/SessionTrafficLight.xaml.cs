using ClaudeStatusTrafficLights.Models;

namespace ClaudeStatusTrafficLights.Views;

public partial class SessionTrafficLight : System.Windows.Controls.UserControl
{
    public event EventHandler? CloseRequested;

    public string SessionId { get; set; } = string.Empty;

    public SessionTrafficLight()
    {
        InitializeComponent();
    }

    public void SetLabel(string label)
    {
        SessionLabel.Text = label;
    }

    public void SetStatus(ClaudeStatus status)
    {
        TrafficLightControl.SetStatus(status);
    }

    private void CloseButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
