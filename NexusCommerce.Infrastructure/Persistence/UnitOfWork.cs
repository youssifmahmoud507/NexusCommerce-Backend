using Microsoft.Extensions.Logging;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>App-principal unit of work. One SaveChanges per use case; no explicit transactions.</summary>
public sealed class UnitOfWork(NexusAppDbContext context, SqlErrorTranslator translator, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    private readonly NexusAppDbContext _context = context;
    private readonly SqlErrorTranslator _translator = translator;
    private readonly ILogger<UnitOfWork> _logger = logger;

    public Task<Result<int>> SaveChangesAsync(CancellationToken cancellationToken) =>
        EfSaveChanges.SaveAsync(_context, DbPrincipal.App, _translator, _logger, cancellationToken);
}
