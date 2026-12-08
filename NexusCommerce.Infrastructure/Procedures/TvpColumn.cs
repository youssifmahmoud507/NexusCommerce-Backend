namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>One column of a table type. Order must match the SQL table type definition.</summary>
public sealed record TvpColumn(string Name, Type ClrType, bool AllowNull = false);
