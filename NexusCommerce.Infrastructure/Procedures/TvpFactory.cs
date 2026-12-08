using System.Data;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Builds the DataTable for a table-valued parameter from typed rows. Every row is checked against
/// the column list, so a mismatch is a failed Result here instead of an opaque SqlClient error later.
/// An empty row list gives an empty table (never null).
/// </summary>
public static class TvpFactory
{
    public static Result<DataTable> Create<TRow>(
        IReadOnlyList<TvpColumn> columns,
        IEnumerable<TRow> rows,
        Func<TRow, object?[]> toValues)
    {
        if (columns.Count == 0)
        {
            return Fail("A table-valued parameter needs at least one column.");
        }

        if (columns.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != columns.Count ||
            columns.Any(c => string.IsNullOrWhiteSpace(c.Name)))
        {
            return Fail("Table-valued parameter columns need unique, non-empty names.");
        }

        var table = new DataTable();
        foreach (var column in columns)
        {
            var dataColumn = table.Columns.Add(column.Name, column.ClrType);
            dataColumn.AllowDBNull = column.AllowNull;
        }

        var rowNumber = 0;
        foreach (var row in rows)
        {
            rowNumber++;
            var values = toValues(row);

            if (values.Length != columns.Count)
            {
                return Fail($"Row {rowNumber} has {values.Length} values but the table type has {columns.Count} columns.");
            }

            var cells = new object[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i];
                var column = columns[i];

                if (value is null)
                {
                    if (!column.AllowNull)
                        return Fail($"Row {rowNumber}, column {column.Name} cannot be null.");

                    cells[i] = DBNull.Value;
                    continue;
                }

                if (!column.ClrType.IsInstanceOfType(value))
                {
                    return Fail($"Row {rowNumber}, column {column.Name} has the wrong type.");
                }

                cells[i] = value;
            }

            table.Rows.Add(cells);
        }

        return Result.Success(table);
    }

    private static Result<DataTable> Fail(string message) =>
        Result.Failure<DataTable>(Error.Validation("Common.ValidationFailed", message));
}
