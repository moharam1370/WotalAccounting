namespace Wotal.UI.Services;

public enum WotalToastKind { Success, Error, Warning, Info }

public sealed record WotalToastMessage(
    Guid Id,
    string Title,
    string Body,
    WotalToastKind Kind,
    int DurationMilliseconds);

/// <summary>
/// اعلان‌های برنامه در محدودهٔ هر Blazor Circuit؛ بدون وابستگی به MudSnackbar.
/// این سرویس فقط پیام‌های UI را نگه‌داری می‌کند، نه خطاهای دائمی سیستم.
/// </summary>
public sealed class WotalToastService : IDisposable
{
    private readonly object _gate = new();
    private readonly List<WotalToastMessage> _items = new();
    private readonly CancellationTokenSource _lifetime = new();
    private bool _disposed;

    public event Action? Changed;

    public IReadOnlyList<WotalToastMessage> Messages
    {
        get { lock (_gate) return _items.ToArray(); }
    }

    public void Success(string body, int durationMilliseconds = 3500) =>
        Show("عملیات موفق", body, WotalToastKind.Success, durationMilliseconds);

    public void Error(string body, int durationMilliseconds = 5000) =>
        Show("خطا در عملیات", body, WotalToastKind.Error, durationMilliseconds);

    public void Warning(string title, string body, int durationMilliseconds = 5500) =>
        Show(title, body, WotalToastKind.Warning, durationMilliseconds);

    public void Info(string body, int durationMilliseconds = 3500) =>
        Show("اطلاع‌رسانی", body, WotalToastKind.Info, durationMilliseconds);

    public void Show(string title, string body, WotalToastKind kind, int durationMilliseconds = 3500)
    {
        var duration = Math.Clamp(durationMilliseconds, 1000, 60000);
        var toast = new WotalToastMessage(Guid.NewGuid(), title, body, kind, duration);
        lock (_gate)
        {
            if (_disposed) return;
            if (_items.Count == 3) _items.RemoveAt(0);
            _items.Add(toast);
        }
        Changed?.Invoke();
        _ = DismissAfterAsync(toast.Id, duration);
    }

    public void Dismiss(Guid id)
    {
        bool changed;
        lock (_gate)
        {
            if (_disposed) return;
            changed = _items.RemoveAll(m => m.Id == id) > 0;
        }
        if (changed) Changed?.Invoke();
    }

    private async Task DismissAfterAsync(Guid id, int duration)
    {
        try
        {
            await Task.Delay(duration, _lifetime.Token);
            Dismiss(id);
        }
        catch (OperationCanceledException) { }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _items.Clear();
        }
        _lifetime.Cancel();
        _lifetime.Dispose();
        Changed = null;
    }
}
