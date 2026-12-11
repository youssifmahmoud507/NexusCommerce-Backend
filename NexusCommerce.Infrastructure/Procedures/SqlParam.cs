using System.Data;
using Microsoft.Data.SqlClient;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// One typed stored-procedure parameter. Types, sizes, precision and scale are set exactly,
/// so SqlClient never infers a type (no implicit-conversion surprises, NULLs are typed).
/// Factories that can reject a value return a failed Result; none of them throws.
/// Parameter names are constants in gateways, never built from input.
/// </summary>
public sealed record SqlParam
{
    private const decimal MaxMoney18x2 = 9_999_999_999_999_999.99m;

    private SqlParam(string name, SqlDbType dbType, ParameterDirection direction, int? size = null, byte? precision = null, byte? scale = null, object? value = null, string? typeName = null)
    {
        Name = NormalizeName(name);
        DbType = dbType;
        Direction = direction;
        Size = size;
        Precision = precision;
        Scale = scale;
        Value = value;
        TypeName = typeName;
    }

    /// <summary>Always starts with '@'.</summary>
    public string Name { get; }

    public SqlDbType DbType { get; }

    public ParameterDirection Direction { get; }

    public int? Size { get; }

    public byte? Precision { get; }

    public byte? Scale { get; }

    /// <summary>null means SQL NULL (sent as a typed DBNull).</summary>
    public object? Value { get; }

    /// <summary>Table type name for structured parameters.</summary>
    public string? TypeName { get; }

    public bool IsOutput => Direction == ParameterDirection.Output;

    // ---------- input factories ----------

    public static SqlParam Guid(string name, System.Guid? value) =>
        new(name, SqlDbType.UniqueIdentifier, ParameterDirection.Input, value: (object?)value);

    public static SqlParam Int(string name, int? value) =>
        new(name, SqlDbType.Int, ParameterDirection.Input, value: (object?)value);

    public static SqlParam TinyInt(string name, byte? value) =>
        new(name, SqlDbType.TinyInt, ParameterDirection.Input, value: (object?)value);

    /// <summary>binary(32). null is a typed NULL; any other length is rejected.</summary>
    public static Result<SqlParam> Binary32(string name, byte[]? value)
    {
        if (value is not null && value.Length != 32)
        {
            return Result.Failure<SqlParam>(Invalid(name, "must be exactly 32 bytes"));
        }

        return Result.Success(new SqlParam(name, SqlDbType.Binary, ParameterDirection.Input, size: 32, value: value));
    }

    /// <summary>decimal(18,2). More than 2 decimals or more than 18 digits is rejected, never rounded.</summary>
    public static Result<SqlParam> Money(string name, decimal? value)
    {
        if (value.HasValue && !IsMoneyRepresentable(value.Value))
        {
            return Result.Failure<SqlParam>(Invalid(name, "is not a valid decimal(18,2) amount"));
        }

        return Result.Success(new SqlParam(
            name, SqlDbType.Decimal, ParameterDirection.Input, precision: 18, scale: 2, value: (object?)value));
    }

    /// <summary>datetime2(3). Requires Kind=Utc; the value is floored to milliseconds.</summary>
    public static Result<SqlParam> DateTimeUtc(string name, DateTime? value)
    {
        object? stored = null;

        if (value.HasValue)
        {
            var normalized = UtcTime.Normalize(value.Value);
            if (!normalized.TryGetValue(out var utc))
            {
                return Result.Failure<SqlParam>(normalized.Error);
            }

            stored = utc;
        }

        return Result.Success(new SqlParam(name, SqlDbType.DateTime2, ParameterDirection.Input, scale: 3, value: stored));
    }

    /// <summary>varchar(size). size = -1 means max. A longer value is rejected, never truncated.</summary>
    public static Result<SqlParam> VarChar(string name, string? value, int size) =>
        Text(name, SqlDbType.VarChar, value, size, 8000);

    /// <summary>nvarchar(size). size = -1 means max. A longer value is rejected, never truncated.</summary>
    public static Result<SqlParam> NVarChar(string name, string? value, int size) =>
        Text(name, SqlDbType.NVarChar, value, size, 4000);

    /// <summary>Table-valued parameter. An empty table is allowed; null is not.</summary>
    public static Result<SqlParam> Structured(string name, string typeName, DataTable? table)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return Result.Failure<SqlParam>(Invalid(name, "needs a table type name"));
        }

        if (table is null)
        {
            return Result.Failure<SqlParam>(Invalid(name, "needs a table (use an empty table for no rows)"));
        }

        return Result.Success(new SqlParam(name, SqlDbType.Structured, ParameterDirection.Input, value: table, typeName: typeName));
    }

    // ---------- output factories ----------

    public static SqlParam OutputInt(string name) =>
        new(name, SqlDbType.Int, ParameterDirection.Output);

    public static SqlParam OutputBigInt(string name) =>
        new(name, SqlDbType.BigInt, ParameterDirection.Output);

    public static SqlParam OutputTinyInt(string name) =>
        new(name, SqlDbType.TinyInt, ParameterDirection.Output);

    public static SqlParam OutputBit(string name) =>
        new(name, SqlDbType.Bit, ParameterDirection.Output);

    public static SqlParam OutputGuid(string name) =>
        new(name, SqlDbType.UniqueIdentifier, ParameterDirection.Output);

    public static Result<SqlParam> OutputVarChar(string name, int size) => IsValidTextSize(size, 8000) ? Result.Success(new SqlParam(name, SqlDbType.VarChar, ParameterDirection.Output, size: size)) : Result.Failure<SqlParam>(Invalid(name, "has an invalid size"));

    // ---------- conversion ----------

    public SqlParameter ToSqlParameter()
    {
        var parameter = new SqlParameter
        {
            ParameterName = Name,
            SqlDbType = DbType,
            Direction = Direction
        };

        if (Size.HasValue) parameter.Size = Size.Value;
        if (Precision.HasValue) parameter.Precision = Precision.Value;
        if (Scale.HasValue) parameter.Scale = Scale.Value;
        if (TypeName is not null) parameter.TypeName = TypeName;
        if (Direction != ParameterDirection.Output) parameter.Value = Value ?? DBNull.Value;

        return parameter;
    }

    // ---------- helpers ----------

    private static Result<SqlParam> Text(string name, SqlDbType type, string? value, int size, int maxFixedSize)
    {
        if (!IsValidTextSize(size, maxFixedSize))
        {
            return Result.Failure<SqlParam>(Invalid(name, "has an invalid size"));
        }

        if (value is not null && size != -1 && value.Length > size)
        {
            return Result.Failure<SqlParam>(Invalid(name, $"is longer than {size} characters"));
        }

        return Result.Success(new SqlParam(name, type, ParameterDirection.Input, size: size, value: value));
    }

    private static bool IsValidTextSize(int size, int maxFixedSize) =>
        size == -1 || (size >= 1 && size <= maxFixedSize);

    private static bool IsMoneyRepresentable(decimal value) =>
        Math.Abs(value) <= MaxMoney18x2 &&
        decimal.Round(value, 2, MidpointRounding.ToZero) == value;

    private static string NormalizeName(string? name) => string.IsNullOrWhiteSpace(name) ? "@" : name.StartsWith('@') ? name : "@" + name;

    private static Error Invalid(string name, string problem) =>
        Error.Validation("Common.ValidationFailed", $"Procedure parameter {NormalizeName(name)} {problem}.");
}
