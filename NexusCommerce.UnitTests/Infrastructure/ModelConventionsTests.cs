using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence.Conventions;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ModelConventionsTests
{
    public sealed class ProbeParent
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? SeenAt { get; set; }
        public decimal Amount { get; set; }
        public decimal? OptionalAmount { get; set; }
        public List<ProbeChild> Children { get; set; } = new();
    }

    public sealed class ProbeChild
    {
        public Guid Id { get; set; }
        public Guid ParentId { get; set; }
        public ProbeParent Parent { get; set; } = null!;
        public decimal Rate { get; set; }
    }

    public sealed class ProbeOther
    {
        public Guid Id { get; set; }
    }

    // The catalog's first table is used as the "trigger table", so the test does not guess table names.
    private static readonly string TriggerTable =
        TriggerCatalog.Entries.FirstOrDefault()?.Table ?? "TriggerCatalogIsEmpty";

    private sealed class ProbeContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseSqlServer("Server=.;Database=Probe;Connect Timeout=5");

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProbeParent>(e =>
            {
                e.ToTable(TriggerTable);
                e.HasKey(x => x.Id);
                e.MarkWritable(DbPrincipal.App, DbPrincipal.Ops);
            });

            modelBuilder.Entity<ProbeChild>(e =>
            {
                e.ToTable("ProbeChildNoTrigger");
                e.HasKey(x => x.Id);
                e.Property(x => x.Rate).HasPrecision(5, 4);
                e.HasOne(x => x.Parent).WithMany(p => p.Children).HasForeignKey(x => x.ParentId);
                e.MarkReadOnly();
            });

            modelBuilder.Entity<ProbeOther>(e => e.ToTable("NotATriggerTableXyz"));

            NexusModelConventions.Apply(modelBuilder.Model);
        }
    }

    private static IModel BuildModel()
    {
        using var context = new ProbeContext();
        return context.GetService<IDesignTimeModel>().Model;
    }

    // U-22
    [Fact]
    public void DateTime_IsDatetime2With3Digits_AndUtcConverter()
    {
        var parent = BuildModel().FindEntityType(typeof(ProbeParent))!;

        Assert.Equal("datetime2(3)", parent.FindProperty(nameof(ProbeParent.CreatedAt))!.GetColumnType());
        Assert.Equal("datetime2(3)", parent.FindProperty(nameof(ProbeParent.SeenAt))!.GetColumnType());
        Assert.IsType<UtcDateTimeConverter>(parent.FindProperty(nameof(ProbeParent.CreatedAt))!.GetValueConverter());
    }

    [Fact]
    public void Decimal_DefaultsTo18And2_ExplicitPrecisionIsKept()
    {
        var model = BuildModel();
        var parent = model.FindEntityType(typeof(ProbeParent))!;
        var child = model.FindEntityType(typeof(ProbeChild))!;

        Assert.Equal("decimal(18,2)", parent.FindProperty(nameof(ProbeParent.Amount))!.GetColumnType());
        Assert.Equal("decimal(18,2)", parent.FindProperty(nameof(ProbeParent.OptionalAmount))!.GetColumnType());
        Assert.Equal("decimal(5,4)", child.FindProperty(nameof(ProbeChild.Rate))!.GetColumnType());
    }

    [Fact]
    public void ForeignKeys_AreRestrict()
    {
        var child = BuildModel().FindEntityType(typeof(ProbeChild))!;

        Assert.All(child.GetForeignKeys(), fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
    }

    [Fact]
    public void GuidKeys_AreValueGeneratedNever()
    {
        var model = BuildModel();

        Assert.Equal(ValueGenerated.Never, model.FindEntityType(typeof(ProbeParent))!.FindProperty("Id")!.ValueGenerated);
        Assert.Equal(ValueGenerated.Never, model.FindEntityType(typeof(ProbeChild))!.FindProperty("Id")!.ValueGenerated);
    }

    [Fact]
    public void AnnotationHelpers_WriteTheExpectedValues()
    {
        var model = BuildModel();

        Assert.Equal("App,Ops", model.FindEntityType(typeof(ProbeParent))!.FindAnnotation(NexusAnnotations.WritableBy)!.Value);
        Assert.Equal("ReadOnly", model.FindEntityType(typeof(ProbeChild))!.FindAnnotation(NexusAnnotations.Access)!.Value);
    }

    // U-28
    [Fact]
    public void OutputClause_IsDisabledOnlyForCatalogTables()
    {
        Assert.True(TriggerCatalog.Entries.Count > 0, "TriggerCatalog is empty: run tools/Generate-TriggerCatalog.ps1 first.");

        var model = BuildModel();

        Assert.False(model.FindEntityType(typeof(ProbeParent))!.IsSqlOutputClauseUsed());
        Assert.True(model.FindEntityType(typeof(ProbeOther))!.IsSqlOutputClauseUsed());
        Assert.True(model.FindEntityType(typeof(ProbeChild))!.IsSqlOutputClauseUsed());
    }
}



