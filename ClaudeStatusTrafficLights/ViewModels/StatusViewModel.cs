using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ClaudeStatusTrafficLights.Models;

namespace ClaudeStatusTrafficLights.ViewModels;

public class StatusViewModel : INotifyPropertyChanged
{
    public ObservableCollection<SessionInfo> ActiveSessions { get; } = [];

    public StatusViewModel()
    {
        ActiveSessions.Add(new SessionInfo("default") { Label = "default", Status = ClaudeStatus.Initialization });
    }

    public void UpdateSessionStatus(string sessionId, ClaudeStatus status, string label)
    {
        var session = FindOrCreateSession(sessionId);
        session.Status = status;
        session.Label = label;
        session.LastUpdate = DateTime.Now;
    }

    public void RemoveSession(string sessionId)
    {
        var session = ActiveSessions.FirstOrDefault(s => s.SessionId == sessionId);
        if (session != null)
            ActiveSessions.Remove(session);
    }

    public void RefreshSessions()
    {
        ActiveSessions.Clear();
    }

    private SessionInfo FindOrCreateSession(string sessionId)
    {
        var session = ActiveSessions.FirstOrDefault(s => s.SessionId == sessionId);
        if (session == null)
        {
            session = new SessionInfo(sessionId);
            ActiveSessions.Add(session);
        }
        return session;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
