using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wotal.Warehouse.Domain;

namespace Wotal.Warehouse.Persistence;

public sealed class StockOpeningSheetConfig : IEntityTypeConfiguration<StockOpeningSheet>
{
    public void Configure(EntityTypeBuilder<StockOpeningSheet> builder)
    {
        builder.ToTable("StockOpeningSheets", "wh");
        builder.HasIndex(x => new { x.CompanyId, x.FiscalYearId, x.Number }).IsUnique();
    }
}
