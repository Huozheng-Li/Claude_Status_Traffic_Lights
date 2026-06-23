using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using ClaudeStatusTrafficLights.Models;
using ClaudeStatusTrafficLights.Services;
using ClaudeStatusTrafficLights.ViewModels;

namespace ClaudeStatusTrafficLights;

public partial class MainWindow : System.Windows.Window
{
    private readonly StatusViewModel _viewModel;
    private readonly HookService _hookService;
    private readonly System.Windows.Forms.NotifyIcon _trayIcon;
    private readonly Dictionary<string, Views.SessionTrafficLight> _sessionLights = new();

    public MainWindow()
    {
        InitializeComponent();
        MouseLeftButtonDown += Window_MouseLeftButtonDown;

        _viewModel = new StatusViewModel();
        _viewModel.ActiveSessions.CollectionChanged += ActiveSessions_CollectionChanged;

        foreach (var session in _viewModel.ActiveSessions)
        {
            session.PropertyChanged += Session_PropertyChanged;
        }

        _hookService = new HookService(_viewModel);
        _hookService.Start();

        _trayIcon = new System.Windows.Forms.NotifyIcon();
        _trayIcon.Icon = LoadEmbeddedIcon("logo.png");
        _trayIcon.Text = "Claude Status";
        _trayIcon.Visible = true;

        var contextMenu = new System.Windows.Forms.ContextMenuStrip();
        contextMenu.Items.Add("Show", null, (s, e) => ShowWindow());
        contextMenu.Items.Add("Hide", null, (s, e) => HideWindow());
        contextMenu.Items.Add("Refresh", null, (s, e) => _viewModel.RefreshSessions());
        contextMenu.Items.Add("Exit", null, (s, e) => ExitApplication());
        _trayIcon.ContextMenuStrip = contextMenu;

        _trayIcon.DoubleClick += (s, e) => ShowWindow();

        StateChanged += Window_StateChanged;

        SizeWindow();
    }

    private void ActiveSessions_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            if (e.OldItems != null)
            {
                foreach (SessionInfo session in e.OldItems)
                {
                    session.PropertyChanged -= Session_PropertyChanged;
                    if (_sessionLights.TryGetValue(session.SessionId, out var light))
                    {
                        light.CloseRequested -= SessionLight_CloseRequested;
                        SessionsPanel.Children.Remove(light);
                        _sessionLights.Remove(session.SessionId);
                    }
                }
            }

            if (e.NewItems != null)
            {
                foreach (SessionInfo session in e.NewItems)
                {
                    session.PropertyChanged += Session_PropertyChanged;
                    var light = new Views.SessionTrafficLight();
                    light.SessionId = session.SessionId;
                    light.SetLabel(session.Label);
                    light.SetStatus(session.Status);
                    light.CloseRequested += SessionLight_CloseRequested;
                    _sessionLights[session.SessionId] = light;
                    SessionsPanel.Children.Add(light);
                }
            }

            SizeWindow();
        });
    }

    private void Session_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not SessionInfo session) return;

        Dispatcher.Invoke(() =>
        {
            if (!_sessionLights.TryGetValue(session.SessionId, out var light)) return;

            if (e.PropertyName == nameof(SessionInfo.Status))
            {
                light.SetStatus(session.Status);
            }
            else if (e.PropertyName == nameof(SessionInfo.Label))
            {
                light.SetLabel(session.Label);
            }
        });
    }

    private void SessionLight_CloseRequested(object? sender, EventArgs e)
    {
        if (sender is not Views.SessionTrafficLight light) return;
        _viewModel.RemoveSession(light.SessionId);
    }

    private void SizeWindow()
    {
        int count = Math.Max(SessionsPanel.Children.Count, 1);
        Width = 200;
        Height = count * 92 + 32;
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == System.Windows.WindowState.Minimized)
        {
            Hide();
        }
    }

    private void ShowWindow()
    {
        Show();
        WindowState = System.Windows.WindowState.Normal;
        Activate();
    }

    private void HideWindow()
    {
        Hide();
    }

    private void ExitApplication()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _hookService.Stop();
        System.Windows.Application.Current.Shutdown();
    }

    protected override void OnClosed(EventArgs e)
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _hookService.Stop();
        base.OnClosed(e);
    }

    private static System.Drawing.Icon LoadEmbeddedIcon(string resourceName)
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new Exception($"Embedded resource '{resourceName}' not found");
        using var bitmap = new System.Drawing.Bitmap(stream);
        var hIcon = bitmap.GetHicon();
        var icon = System.Drawing.Icon.FromHandle(hIcon);
        return icon;
    }
}
