using Microsoft.Extensions.Logging;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>Ops-principal unit of work.</summary>
public sealed class OpsUnitOfWork : IOpsUnitOfWork
{
    private readonly NexusOpsDbContext _context;
    private readonly SqlErrorTranslator _translator;
    private readonly ILogger<OpsUnitOfWork> _logger;

    public OpsUnitOfWork(NexusOpsDbContext context, SqlErrorTranslator translator, ILogger<OpsUnitOfWork> logger)
    {
        _context = context;
        _translator = translator;
        _logger = logger;
    }

    public Task<Result<int>> SaveChangesAsync(CancellationToken cancellationToken) =>
        EfSaveChanges.SaveAsync(_context, DbPrincipal.Ops, _translator, _logger, cancellationToken);
}
