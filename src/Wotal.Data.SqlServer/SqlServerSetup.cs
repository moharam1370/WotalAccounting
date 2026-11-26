using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wotal.SharedKernel;

namespace Wotal.Data.SqlServer;

public static class SqlServerSetup
{
    public static IServiceCollection AddWotalSqlServer(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<WotalDbContext>(o => o.UseSqlServer(connectionString,
            sql => sql.MigrationsAssembly(typeof(SqlServerSetup).Assembly.FullName)));
        services.AddScoped<IWotalDb>(sp => sp.GetRequiredService<WotalDbContext>());
        return services;
    }
}
