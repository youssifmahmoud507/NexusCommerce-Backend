namespace NexusCommerce.Application.Abstractions.Procedures;

/// <summary>Maps a procedure's @Outcome tinyint to a name. No behavior.</summary>
public readonly record struct ProcedureOutcome(byte Code, string Name);
