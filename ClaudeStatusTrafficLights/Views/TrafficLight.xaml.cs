using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ClaudeStatusTrafficLights.Models;
using Color = System.Windows.Media.Color;

namespace ClaudeStatusTrafficLights.Views;

public partial class TrafficLight : System.Windows.Controls.UserControl
{
    private readonly DispatcherTimer _timer;
    private DateTime _cycleStart;
    private AnimationKind _animation;
    private Ellipse? _blinkLight1, _blinkLight2;
    private Ellipse? _blinkGlow1, _blinkGlow2;
    private Color _blinkOnColor1, _blinkOnColor2;
    private Color _blinkOffColor1, _blinkOffColor2;

    private static readonly Color OffRed    = Color.FromRgb(0x0D, 0x00, 0x00);
    private static readonly Color OffYellow = Color.FromRgb(0x0D, 0x0A, 0x00);
    private static readonly Color OffGreen  = Color.FromRgb(0x00, 0x0D, 0x00);

    private static readonly Color OnRed    = Color.FromRgb(0xFF, 0x20, 0x20);
    private static readonly Color OnYellow = Color.FromRgb(0xFF, 0xBB, 0x00);
    private static readonly Color OnGreen  = Color.FromRgb(0x00, 0xFF, 0x66);

    private enum AnimationKind { None, RunningLight, SingleBlink, AlternatingBlink }

    public TrafficLight()
    {
        InitializeComponent();
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16) // ~60fps
        };
        _timer.Tick += OnTick;
    }

    public void SetStatus(ClaudeStatus status)
    {
        _timer.Stop();
        ResetAllLights();

        switch (status)
        {
            case ClaudeStatus.Initialization:
                StartRunningLight();
                break;
            case ClaudeStatus.Idle:
                SetSteady(GreenLight, GreenGlow, OnGreen);
                break;
            case ClaudeStatus.Thinking:
                StartAlternatingBlink(RedLight, RedGlow, OnRed, YellowLight, YellowGlow, OnYellow);
                break;
            case ClaudeStatus.Executing:
                StartSingleBlink(YellowLight, YellowGlow, OnYellow);
                break;
            case ClaudeStatus.Generating:
                StartAlternatingBlink(YellowLight, YellowGlow, OnYellow, GreenLight, GreenGlow, OnGreen);
                break;
            case ClaudeStatus.Waiting:
                StartSingleBlink(RedLight, RedGlow, OnRed);
                break;
            case ClaudeStatus.Success:
                SetSteady(GreenLight, GreenGlow, OnGreen);
                break;
            case ClaudeStatus.Failed:
                SetSteady(RedLight, RedGlow, OnRed);
                break;
        }
    }

    private void ResetAllLights()
    {
        ApplyLightState(RedLight, RedGlow, OffRed, 0);
        ApplyLightState(YellowLight, YellowGlow, OffYellow, 0);
        ApplyLightState(GreenLight, GreenGlow, OffGreen, 0);
    }

    private static void ApplyLightState(Ellipse light, Ellipse glow, Color fill, double glowOpacity)
    {
        light.Fill = new SolidColorBrush(fill);
        glow.Opacity = glowOpacity;
    }

    private void SetSteady(Ellipse light, Ellipse glow, Color onColor)
    {
        ApplyLightState(light, glow, onColor, 1.0);
    }

    // ==================== Running Light (1.25s cycle) ====================

    private void StartRunningLight()
    {
        _animation = AnimationKind.RunningLight;
        _cycleStart = DateTime.UtcNow;
        _timer.Start();
    }

    private void TickRunningLight(double t)
    {
        // Red: 0.00s start, peak 0.125s, off 0.25s, dark 0.25-1.25s
        // Glow: start 0.00, peak 0.12, end 0.25 (sync with light off)
        double r = CalcLight(t, 0.00, 0.25);
        double rGlow = CalcGlow(t, 0.00, 0.12, 0.25);

        // Yellow: 0.25s start, peak 0.375s, off 0.50s, dark 0.50-1.25s
        // Glow: start 0.25, peak 0.37, end 0.50 (sync with light off)
        double y = CalcLight(t, 0.25, 0.25);
        double yGlow = CalcGlow(t, 0.25, 0.37, 0.50);

        // Green: 0.50s start, peak 0.625s, off 0.75s, dark 0.75-1.25s
        // Glow: start 0.50, peak 0.62, end 0.75 (sync with light off)
        double g = CalcLight(t, 0.50, 0.25);
        double gGlow = CalcGlow(t, 0.50, 0.62, 0.75);

        ApplyLightState(RedLight, RedGlow, LerpColor(OffRed, OnRed, r), rGlow);
        ApplyLightState(YellowLight, YellowGlow, LerpColor(OffYellow, OnYellow, y), yGlow);
        ApplyLightState(GreenLight, GreenGlow, LerpColor(OffGreen, OnGreen, g), gGlow);
    }

    // ==================== Single Blink (2.0s cycle) ====================

    private void StartSingleBlink(Ellipse light, Ellipse glow, Color onColor)
    {
        _animation = AnimationKind.SingleBlink;
        _blinkLight1 = light;
        _blinkGlow1 = glow;
        _blinkOnColor1 = onColor;
        _blinkOffColor1 = GetOffColor(light);
        _cycleStart = DateTime.UtcNow;
        _timer.Start();
    }

    private void TickSingleBlink(double t)
    {
        // Light: 0-0.5 fade in, 0.5-1.0 hold, 1.0-1.5 fade out, 1.5-2.0 dark
        double lightVal = 0.0;
        if (t < 0.5) lightVal = t / 0.5;
        else if (t < 1.0) lightVal = 1.0;
        else if (t < 1.5) lightVal = 1.0 - (t - 1.0) / 0.5;

        // Glow: 0-0.6 slow fade in, 0.6-1.0 hold, 1.0-1.5 fade out (sync with light)
        double glowVal = 0.0;
        if (t < 0.6) glowVal = t / 0.6;
        else if (t < 1.0) glowVal = 1.0;
        else if (t < 1.5) glowVal = 1.0 - (t - 1.0) / 0.5;

        ApplyLightState(_blinkLight1!, _blinkGlow1!,
            LerpColor(_blinkOffColor1, _blinkOnColor1, lightVal), glowVal);
    }

    // ==================== Alternating Blink (2.0s cycle) ====================

    private void StartAlternatingBlink(
        Ellipse light1, Ellipse glow1, Color onColor1,
        Ellipse light2, Ellipse glow2, Color onColor2)
    {
        _animation = AnimationKind.AlternatingBlink;
        _blinkLight1 = light1;
        _blinkGlow1 = glow1;
        _blinkOnColor1 = onColor1;
        _blinkOffColor1 = GetOffColor(light1);
        _blinkLight2 = light2;
        _blinkGlow2 = glow2;
        _blinkOnColor2 = onColor2;
        _blinkOffColor2 = GetOffColor(light2);
        _cycleStart = DateTime.UtcNow;
        _timer.Start();
    }

    private void TickAlternatingBlink(double t)
    {
        // Light1: 0-0.5 on, 0.5-1.0 peak, 1.0-1.5 off, 1.5-2.0 dark
        double l1 = 0.0;
        if (t < 0.5) l1 = t / 0.5;
        else if (t < 1.0) l1 = 1.0;
        else if (t < 1.5) l1 = 1.0 - (t - 1.0) / 0.5;

        double g1 = 0.0;
        if (t < 0.6) g1 = t / 0.6;
        else if (t < 1.0) g1 = 1.0;
        else if (t < 1.5) g1 = 1.0 - (t - 1.0) / 0.5;

        // Light2: 0-0.5 dark, 0.5-1.0 on, 1.0-1.5 peak, 1.5-2.0 off
        double l2 = 0.0;
        if (t >= 0.5 && t < 1.0) l2 = (t - 0.5) / 0.5;
        else if (t >= 1.0 && t < 1.5) l2 = 1.0;
        else if (t >= 1.5) l2 = 1.0 - (t - 1.5) / 0.5;

        double g2 = 0.0;
        if (t >= 0.5 && t < 1.1) g2 = (t - 0.5) / 0.6;
        else if (t >= 1.1 && t < 1.5) g2 = 1.0;
        else if (t >= 1.5) g2 = 1.0 - (t - 1.5) / 0.5;

        ApplyLightState(_blinkLight1!, _blinkGlow1!,
            LerpColor(_blinkOffColor1, _blinkOnColor1, l1), g1);
        ApplyLightState(_blinkLight2!, _blinkGlow2!,
            LerpColor(_blinkOffColor2, _blinkOnColor2, l2), g2);
    }

    // ==================== Timer Tick ====================

    private void OnTick(object? sender, EventArgs e)
    {
        double elapsed = (DateTime.UtcNow - _cycleStart).TotalSeconds;

        switch (_animation)
        {
            case AnimationKind.RunningLight:
                TickRunningLight(elapsed % 1.25);
                break;
            case AnimationKind.SingleBlink:
                TickSingleBlink(elapsed % 2.0);
                break;
            case AnimationKind.AlternatingBlink:
                TickAlternatingBlink(elapsed % 2.0);
                break;
        }
    }

    // ==================== Helpers ====================

    private static double CalcLight(double t, double start, double duration)
    {
        double half = duration / 2.0;
        double end = start + duration;
        if (t < start || t >= end) return 0.0;
        if (t < start + half) return (t - start) / half;
        return 1.0 - (t - start - half) / half;
    }

    private static double CalcGlow(double t, double start, double peak, double end)
    {
        if (t < start || t >= end) return 0.0;
        if (t < peak) return (t - start) / (peak - start);
        return 1.0 - (t - peak) / (end - peak);
    }

    private static Color LerpColor(Color a, Color b, double t)
    {
        return Color.FromArgb(
            (byte)(a.A + (b.A - a.A) * t),
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));
    }

    private Color GetOffColor(Ellipse light)
    {
        if (light == RedLight) return OffRed;
        if (light == YellowLight) return OffYellow;
        return OffGreen;
    }
}
