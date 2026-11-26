using System.Net.Http.Json;

namespace Wotal.Web.Services;

public record DepartmentDto(Guid Id, string Code, string Title, Guid? ParentDepartmentId, bool IsActive);
public record CreateDepartmentRequest(string Code, string Title, Guid? ParentDepartmentId);

public class HrApiClient(HttpClient http)
{
    public async Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        return await http.GetFromJsonAsync<List<DepartmentDto>>("/api/hr/departments", ct) ?? [];
    }

    public async Task<(bool Success, string? Error)> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("/api/hr/departments", request, ct);
        if (response.IsSuccessStatusCode)
            return (true, null);

        var error = await response.Content.ReadAsStringAsync(ct);
        return (false, string.IsNullOrWhiteSpace(error) ? "خطا در ثبت اطلاعات" : error);
    }
}
