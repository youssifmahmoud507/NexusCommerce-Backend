using System.Data;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class TvpFactoryTests
{
    private static readonly TvpColumn[] Columns =
    {
        new("Id", typeof(Guid)),
        new("Quantity", typeof(int)),
        new("Note", typeof(string), AllowNull: true)
    };

    private sealed record Row(Guid Id, int Quantity, string? Note);

    private static object?[] ToValues(Row r) => new object?[] { r.Id, r.Quantity, r.Note };

    [Fact]
    public void Create_BuildsTableInColumnOrder()
    {
        var a = new Row(Guid.NewGuid(), 2, "x");
        var b = new Row(Guid.NewGuid(), 5, null);

        var result = TvpFactory.Create(Columns, new[] { a, b }, ToValues);

        Assert.True(result.TryGetValue(out var table));
        Assert.Equal(new[] { "Id", "Quantity", "Note" }, table.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName));
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal(a.Id, table.Rows[0]["Id"]);
        Assert.Equal(5, table.Rows[1]["Quantity"]);
        Assert.Equal(DBNull.Value, table.Rows[1]["Note"]);
    }

    [Fact]
    public void Create_NoRows_GivesEmptyTableNotNull()
    {
        var result = TvpFactory.Create(Columns, Array.Empty<Row>(), ToValues);

        Assert.True(result.TryGetValue(out var table));
        Assert.Empty(table.Rows.Cast<System.Data.DataRow>());
        Assert.Equal(3, table.Columns.Count);
    }

    [Fact]
    public void Create_WrongValueCount_Fails()
    {
        var result = TvpFactory.Create(Columns, new[] { new Row(Guid.NewGuid(), 1, null) },
            r => new object?[] { r.Id, r.Quantity });

        Assert.True(result.IsFailure);
        Assert.Equal("Common.ValidationFailed", result.Error.Code);
    }

    [Fact]
    public void Create_NullInNonNullableColumn_Fails()
    {
        var result = TvpFactory.Create(Columns, new[] { new Row(Guid.NewGuid(), 1, null) },
            r => new object?[] { null, r.Quantity, r.Note });

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_WrongType_Fails()
    {
        var result = TvpFactory.Create(Columns, new[] { new Row(Guid.NewGuid(), 1, null) },
            r => new object?[] { r.Id, "not-an-int", r.Note });

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_NoColumns_Fails() =>
        Assert.True(TvpFactory.Create(Array.Empty<TvpColumn>(), Array.Empty<Row>(), ToValues).IsFailure);

    [Fact]
    public void Create_DuplicateColumnNames_Fails()
    {
        var columns = new TvpColumn[] { new("Id", typeof(Guid)), new("id", typeof(Guid)) };

        Assert.True(TvpFactory.Create(columns, Array.Empty<Row>(), ToValues).IsFailure);
    }

    [Fact]
    public void FailureMessage_DoesNotLeakValues()
    {
        var result = TvpFactory.Create(Columns, new[] { new Row(Guid.NewGuid(), 1, "secret-note-xyz") },
            r => new object?[] { r.Id, "wrong", r.Note });

        Assert.DoesNotContain("secret-note-xyz", result.Error.Message);
    }
}
