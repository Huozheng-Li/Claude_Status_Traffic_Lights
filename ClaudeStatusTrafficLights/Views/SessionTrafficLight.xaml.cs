using ClaudeStatusTrafficLights.Models;

namespace ClaudeStatusTrafficLights.Views;

public partial class SessionTrafficLight : System.Windows.Controls.UserControl
{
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
}
