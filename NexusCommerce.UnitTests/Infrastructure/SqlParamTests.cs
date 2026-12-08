using System.Data;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SqlParamTests
{
    private static SqlParam Ok(Result<SqlParam> result)
    {
        Assert.True(result.TryGetValue(out var value), result.Error.Message);
        return value;
    }

    // U-16: Binary32
    [Fact]
    public void Binary32_Null_IsTypedNullOfSize32()
    {
        var p = Ok(SqlParam.Binary32("RequestHash", null)).ToSqlParameter();

        Assert.Equal("@RequestHash", p.ParameterName);
        Assert.Equal(SqlDbType.Binary, p.SqlDbType);
        Assert.Equal(32, p.Size);
        Assert.Equal(DBNull.Value, p.Value);
    }

    [Fact]
    public void Binary32_32Bytes_IsAccepted()
    {
        var bytes = new byte[32];
        bytes[0] = 7;

        var p = Ok(SqlParam.Binary32("@RequestHash", bytes)).ToSqlParameter();

        Assert.Equal(bytes, (byte[])p.Value);
        Assert.Equal("@RequestHash", p.ParameterName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    [InlineData(33)]
    public void Binary32_WrongLength_IsRejected(int length)
    {
        var result = SqlParam.Binary32("RequestHash", new byte[length]);

        Assert.True(result.IsFailure);
        Assert.Equal("Common.ValidationFailed", result.Error.Code);
    }

    // U-16: Money
    [Fact]
    public void Money_HasPrecision18Scale2()
    {
        var p = Ok(SqlParam.Money("Amount", 12.5m)).ToSqlParameter();

        Assert.Equal(SqlDbType.Decimal, p.SqlDbType);
        Assert.Equal(18, p.Precision);
        Assert.Equal(2, p.Scale);
        Assert.Equal(12.5m, p.Value);
    }

    [Fact]
    public void Money_Null_IsTypedNull() =>
        Assert.Equal(DBNull.Value, Ok(SqlParam.Money("Amount", null)).ToSqlParameter().Value);

    [Theory]
    [InlineData("1.001")]
    [InlineData("0.005")]
    [InlineData("10000000000000000.00")]
    [InlineData("-10000000000000000.00")]
    public void Money_Unrepresentable_IsRejectedNotRounded(string text)
    {
        var amount = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        Assert.True(SqlParam.Money("Amount", amount).IsFailure);
    }

    [Theory]
    [InlineData("-5.25")]
    [InlineData("9999999999999999.99")]
    public void Money_NegativeAndMaximum_AreAccepted(string text)
    {
        var amount = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        Assert.True(SqlParam.Money("Amount", amount).IsSuccess);
    }

    // U-16: DateTimeUtc
    [Fact]
    public void DateTimeUtc_FloorsToMillisecondsWithScale3()
    {
        var input = new DateTime(2026, 12, 8, 7, 0, 0, DateTimeKind.Utc).AddTicks(3_456_789);

        var p = Ok(SqlParam.DateTimeUtc("At", input)).ToSqlParameter();

        Assert.Equal(SqlDbType.DateTime2, p.SqlDbType);
        Assert.Equal(3, p.Scale);
        Assert.Equal(new DateTime(2026, 12, 8, 7, 0, 0, 345, DateTimeKind.Utc), p.Value);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void DateTimeUtc_NonUtc_IsRejected(DateTimeKind kind) =>
        Assert.True(SqlParam.DateTimeUtc("At", new DateTime(2026, 1, 1, 0, 0, 0, kind)).IsFailure);

    [Fact]
    public void DateTimeUtc_Null_IsTypedNull() =>
        Assert.Equal(DBNull.Value, Ok(SqlParam.DateTimeUtc("At", null)).ToSqlParameter().Value);

    // U-16: VarChar / NVarChar
    [Fact]
    public void VarChar_UsesTheGivenSize()
    {
        var p = Ok(SqlParam.VarChar("Scope", "checkout", 100)).ToSqlParameter();

        Assert.Equal(SqlDbType.VarChar, p.SqlDbType);
        Assert.Equal(100, p.Size);
        Assert.Equal("checkout", p.Value);
    }

    [Fact]
    public void VarChar_LongerThanSize_IsRejectedNotTruncated()
    {
        var result = SqlParam.VarChar("RequestKey", new string('a', 57), 56);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void VarChar_ExactlyTheSize_IsAccepted() =>
        Assert.True(SqlParam.VarChar("RequestKey", new string('a', 56), 56).IsSuccess);

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(8001)]
    public void VarChar_BadSize_IsRejected(int size) =>
        Assert.True(SqlParam.VarChar("X", "a", size).IsFailure);

    [Fact]
    public void VarChar_MaxSize_AllowsAnyLength() =>
        Assert.True(SqlParam.VarChar("X", new string('a', 20_000), -1).IsSuccess);

    [Fact]
    public void NVarChar_HasOwnTypeAndLimit()
    {
        var p = Ok(SqlParam.NVarChar("Name", "x", 200)).ToSqlParameter();

        Assert.Equal(SqlDbType.NVarChar, p.SqlDbType);
        Assert.Equal(200, p.Size);
        Assert.True(SqlParam.NVarChar("Name", "x", 4001).IsFailure);
    }

    [Fact]
    public void VarChar_Null_IsTypedNullWithSize()
    {
        var p = Ok(SqlParam.VarChar("Note", null, 50)).ToSqlParameter();

        Assert.Equal(DBNull.Value, p.Value);
        Assert.Equal(50, p.Size);
    }

    // U-16: Structured
    [Fact]
    public void Structured_SetsTypeNameAndAcceptsAnEmptyTable()
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(Guid));

        var p = Ok(SqlParam.Structured("Ids", SqlTypeNames.GuidList, table)).ToSqlParameter();

        Assert.Equal(SqlDbType.Structured, p.SqlDbType);
        Assert.Equal("dbo.GuidList", p.TypeName);
        Assert.Same(table, p.Value);
    }

    [Fact]
    public void Structured_NullTableOrName_IsRejected()
    {
        Assert.True(SqlParam.Structured("Ids", SqlTypeNames.GuidList, null).IsFailure);
        Assert.True(SqlParam.Structured("Ids", " ", new DataTable()).IsFailure);
    }

    // simple factories and outputs
    [Fact]
    public void Guid_Int_TinyInt_AreTypedAndNullable()
    {
        var id = Guid.NewGuid();

        var g = SqlParam.Guid("SellerId", id).ToSqlParameter();
        var i = SqlParam.Int("Batch", 10).ToSqlParameter();
        var t = SqlParam.TinyInt("Kind", 3).ToSqlParameter();

        Assert.Equal(SqlDbType.UniqueIdentifier, g.SqlDbType);
        Assert.Equal(id, g.Value);
        Assert.Equal(SqlDbType.Int, i.SqlDbType);
        Assert.Equal(10, i.Value);
        Assert.Equal(SqlDbType.TinyInt, t.SqlDbType);
        Assert.Equal((byte)3, t.Value);

        Assert.Equal(DBNull.Value, SqlParam.Guid("SellerId", null).ToSqlParameter().Value);
        Assert.Equal(DBNull.Value, SqlParam.Int("Batch", null).ToSqlParameter().Value);
        Assert.Equal(DBNull.Value, SqlParam.TinyInt("Kind", null).ToSqlParameter().Value);
    }

    [Fact]
    public void Outputs_AreDeclaredWithExplicitTypes()
    {
        Assert.Equal(SqlDbType.Int, SqlParam.OutputInt("Deleted").ToSqlParameter().SqlDbType);
        Assert.Equal(SqlDbType.BigInt, SqlParam.OutputBigInt("N").ToSqlParameter().SqlDbType);
        Assert.Equal(SqlDbType.TinyInt, SqlParam.OutputTinyInt("Outcome").ToSqlParameter().SqlDbType);
        Assert.Equal(SqlDbType.Bit, SqlParam.OutputBit("Flag").ToSqlParameter().SqlDbType);
        Assert.Equal(SqlDbType.UniqueIdentifier, SqlParam.OutputGuid("Id").ToSqlParameter().SqlDbType);

        var text = Ok(SqlParam.OutputVarChar("Msg", 40));
        Assert.True(text.IsOutput);
        Assert.Equal(ParameterDirection.Output, text.ToSqlParameter().Direction);
        Assert.Equal(40, text.ToSqlParameter().Size);
        Assert.True(SqlParam.OutputVarChar("Msg", 0).IsFailure);
    }

    [Fact]
    public void Name_GetsAtSignExactlyOnce()
    {
        Assert.Equal("@A", SqlParam.Int("A", 1).Name);
        Assert.Equal("@A", SqlParam.Int("@A", 1).Name);
    }

    [Fact]
    public void FailureMessages_AreSafeAndNameTheParameter()
    {
        var result = SqlParam.VarChar("RequestKey", "secret-value-xyz", 3);

        Assert.Contains("@RequestKey", result.Error.Message);
        Assert.DoesNotContain("secret-value-xyz", result.Error.Message);
    }
}
