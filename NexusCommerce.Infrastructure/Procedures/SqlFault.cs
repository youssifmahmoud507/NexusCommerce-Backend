using Microsoft.Data.SqlClient;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Plain description of a SQL Server error, used by the translator and the tests
/// (SqlException cannot be constructed in unit tests). It is diagnostic data for logs only,
/// and is never returned to API callers.
/// </summary>
public sealed record SqlFault(int Number, byte Severity, byte State, string Message, string? Procedure, int LineNumber)
{
    /// <summary>The one adapter from SqlException. Uses the first error, which is the real cause.</summary>
    public static SqlFault FromException(SqlException exception)
    {
        if (exception.Errors.Count > 0)
        {
            var first = exception.Errors[0];
            return new SqlFault(first.Number, first.Class, first.State, first.Message, string.IsNullOrEmpty(first.Procedure) ? null : first.Procedure, first.LineNumber);
        }

        return new SqlFault(exception.Number, exception.Class, exception.State, exception.Message, string.IsNullOrEmpty(exception.Procedure) ? null : exception.Procedure, exception.LineNumber);
    }

    /// <summary>Safe summary without the message text.</summary>
    public override string ToString() =>
        $"SQL {Number} (severity {Severity}, state {State}) in {Procedure ?? "?"}:{LineNumber}";
}
