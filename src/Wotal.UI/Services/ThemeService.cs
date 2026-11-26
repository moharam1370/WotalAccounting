namespace Wotal.UI.Services;
public enum AppTheme { Light, Glass, Dark }
public class ThemeService
{
    public AppTheme Current { get; private set; } = AppTheme.Light;
    public event Action? Changed;
    public void Set(AppTheme t) { if (t == Current) return; Current = t; Changed?.Invoke(); }
}
