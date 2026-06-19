using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClaudeStatusTrafficLights.Models;

public class SessionInfo : INotifyPropertyChanged
{
    private ClaudeStatus _status = ClaudeStatus.Initialization;
    private string _label;

    public string SessionId { get; }

    public string Label
    {
        get => _label;
        set
        {
            if (_label != value)
            {
                _label = value;
                OnPropertyChanged();
            }
        }
    }

    public ClaudeStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                _status = value;
                OnPropertyChanged();
            }
        }
    }

    public DateTime LastUpdate { get; set; } = DateTime.Now;

    public SessionInfo(string sessionId)
    {
        SessionId = sessionId;
        _label = sessionId.Length > 8 ? sessionId[..8] : sessionId;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
