namespace Wotal.SharedKernel;

public interface ICurrentContext
{
    Guid? CompanyId { get; set; }
    Guid? FiscalYearId { get; set; }
    string? UserName { get; set; }
}

public sealed record WorkspaceHeader(string Company, string FiscalYear, bool IsClosed);

public static class CurrentContextExtensions
{
    public static void CopyFrom(this ICurrentContext target, ICurrentContext source)
    {
        target.CompanyId = source.CompanyId;
        target.FiscalYearId = source.FiscalYearId;
        target.UserName = source.UserName;
    }
}

public interface IWotalDb
{
    IQueryable<T> Query<T>() where T : class;
    void Add<T>(T entity) where T : class;
    void Update<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    Task<string?> RunAtomicAsync(Func<Task<string?>> operation);
    void ResetTracking();
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IProfileService
{
    Task<string?> ChangePasswordAsync(string userName, string currentPassword, string newPassword);
}

public record MenuNode(string Title, string? Href = null, string? Permission = null, IReadOnlyList<MenuNode>? Children = null);
public record PermissionDef(string Code, string Title);

public interface IModuleDefinition
{
    string Key { get; }
    string Title { get; }
    int Order { get; }
    IReadOnlyList<MenuNode> Menu { get; }
    IReadOnlyList<PermissionDef> Permissions { get; }
}

public abstract class ModuleBase : IModuleDefinition
{
    public abstract string Key { get; }
    public abstract string Title { get; }
    public abstract int Order { get; }
    public abstract IReadOnlyList<MenuNode> Menu { get; }

    public virtual IReadOnlyList<PermissionDef> Permissions =>
        Flatten(Menu).Where(n => n.Permission != null).Select(n => new PermissionDef(n.Permission!, n.Title)).ToList();

    protected MenuNode Leaf(string title, string slug) => new(title, $"/m/{Key}/{slug}", $"{Key}.{slug}");
    protected static MenuNode Group(string title, params MenuNode[] items) => new(title, Children: items);

    private static IEnumerable<MenuNode> Flatten(IEnumerable<MenuNode> nodes) =>
        nodes.SelectMany(x => x.Children is null ? new[] { x } : Flatten(x.Children));
}
