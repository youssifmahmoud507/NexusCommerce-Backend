namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>Implemented by each module and registered in DI. Module 1 has none.</summary>
public interface ISqlErrorMap
{
    IReadOnlyList<SqlErrorMapping> Mappings { get; }
}
