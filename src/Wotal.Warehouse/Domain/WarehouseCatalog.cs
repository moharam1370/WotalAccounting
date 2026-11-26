using Wotal.SharedKernel;

namespace Wotal.Warehouse.Domain;

public interface IWarehouseDefinition : ICompanyScoped, INumericCoded
{
    string Name { get; set; }
    bool IsActive { get; set; }
}

public sealed class StorageWarehouse : Entity, IWarehouseDefinition
{
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class ItemCategory : Entity, IWarehouseDefinition
{
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class StockUnit : Entity, IWarehouseDefinition
{
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class StockItem : Entity, IWarehouseDefinition
{
    public Guid CompanyId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public Guid CategoryId { get; set; }
    public Guid UnitId { get; set; }
}
