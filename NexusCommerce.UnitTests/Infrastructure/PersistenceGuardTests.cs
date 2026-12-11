using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence;
using NexusCommerce.Infrastructure.Persistence.Conventions;
using NexusCommerce.Infrastructure.Persistence.Interceptors;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class PersistenceGuardTests
{
    public sealed class WritableProbe
    {
        public Guid Id { get; set; }
        public DateTime At { get; set; }
        public DateTime? MaybeAt { get; set; }
        //}

        public sealed class ReadOnlyProbe
        {
            public Guid Id { get; set; }
        }

        private sealed class ProbeContext : NexusDbContextBase
        {
            public ProbeContext()
                : base(
                    new DbContextOptionsBuilder()
                        .UseSqlServer("Server=.;Database=Probe;Connect Timeout=1")
                        .AddInterceptors(new WritableEntityInterceptor(
                            DbPrincipal.App, NullLogger<WritableEntityInterceptor>.Instance))
                        .Options,
                    DbPrincipal.App)
            {
            }

            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                base.OnModelCreating(modelBuilder);

                modelBuilder.Entity<WritableProbe>(e =>
                {
                    e.ToTable("WritableProbe");
                    e.HasKey(x => x.Id);
                    e.MarkWritable(DbPrincipal.App);
                });

                modelBuilder.Entity<ReadOnlyProbe>(e =>
                {
                    e.ToTable("ReadOnlyProbe");
                    e.HasKey(x => x.Id);
                });
            }
        }

        private static readonly SqlErrorTranslator Translator = new(new SqlErrorCatalog(Array.Empty<ISqlErrorMap>()));

        // ---- UtcKindGuard (compensating control for the lenient converter)
        [Theory]
        [InlineData(DateTimeKind.Local)]
        [InlineData(DateTimeKind.Unspecified)]
        public void NonUtcDateTime_IsReported(DateTimeKind kind)
        {
            using var context = new ProbeContext();
            context.Add(new WritableProbe { Id = Guid.NewGuid(), At = new DateTime(2026, 1, 1, 0, 0, 0, kind) });

            Assert.Equal(new[] { "WritableProbe.At" }, UtcKindGuard.Check(context.ChangeTracker));
        }

        [Fact]
        public void UtcAndNullDateTimes_AreAccepted()
        {
            using var context = new ProbeContext();
            context.Add(new WritableProbe
            {
                Id = Guid.NewGuid(),
                At = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                MaybeAt = null
            });

            Assert.Empty(UtcKindGuard.Check(context.ChangeTracker));
        }

        [Fact]
        public void Modified_OnlyChangedProperties_AreChecked()
        {
            using var context = new ProbeContext();
            var entity = new WritableProbe
            {
                Id = Guid.NewGuid(),
                At = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)
            };
            context.Attach(entity); // Unchanged: the old Local value is not being written

            entity.MaybeAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Unspecified);

            Assert.Equal(new[] { "WritableProbe.MaybeAt" }, UtcKindGuard.Check(context.ChangeTracker));
        }

        // ---- blocked saves are detectable
        [Fact]
        public void Interceptor_SuppressesTheSave_AndRecordsTheBlock()
        {
            using var context = new ProbeContext();
            context.Add(new ReadOnlyProbe { Id = Guid.NewGuid() });

            var rows = context.SaveChanges();

            Assert.Equal(0, rows);
            Assert.Equal(new[] { "ReadOnlyProbe" }, context.TakeBlockedSave());
            Assert.Empty(context.TakeBlockedSave());
        }

        [Fact]
        public async Task Interceptor_Async_SuppressesTheSave_AndRecordsTheBlock()
        {
            await using var context = new ProbeContext();
            context.Add(new ReadOnlyProbe { Id = Guid.NewGuid() });

            var rows = await context.SaveChangesAsync();

            Assert.Equal(0, rows);
            Assert.Equal(new[] { "ReadOnlyProbe" }, context.TakeBlockedSave());
        }

        // ---- the unit of work never reports success for a blocked save
        [Fact]
        public async Task SaveAsync_NotWritableEntity_ReturnsFailure_WithoutTouchingTheDatabase()
        {
            await using var context = new ProbeContext();
            context.Add(new ReadOnlyProbe { Id = Guid.NewGuid() });

            var result = await EfSaveChanges.SaveAsync(
                context, DbPrincipal.App, Translator, NullLogger.Instance, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal("Common.Unexpected", result.Error.Code);
        }

        [Fact]
        public async Task SaveAsync_NonUtcValue_ReturnsFailure_WithoutTouchingTheDatabase()
        {
            await using var context = new ProbeContext();
            context.Add(new WritableProbe
            {
                Id = Guid.NewGuid(),
                At = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)
            });

            var result = await EfSaveChanges.SaveAsync(
                context, DbPrincipal.App, Translator, NullLogger.Instance, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal("Common.Unexpected", result.Error.Code);
        }

        [Fact]
        public async Task SaveAsync_CanceledToken_ReturnsCancelled()
        {
            await using var context = new ProbeContext();
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            var result = await EfSaveChanges.SaveAsync(
                context, DbPrincipal.App, Translator, NullLogger.Instance, cts.Token);

            Assert.Equal("Common.Cancelled", result.Error.Code);
        }
    }
}
