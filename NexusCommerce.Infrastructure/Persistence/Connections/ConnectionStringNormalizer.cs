using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.Infrastructure.Persistence.Connections;

/// <summary>
/// The single place that produces the effective connection string, for DbConnectionFactory and the
/// EF contexts. It forces Enlist=false (so no ambient transaction can ever be joined), MARS off,
/// the Application Name and the connect timeout. Pooling stays at the SqlClient default.
/// Command timeout is not a connection-string setting here: the executor and EF apply it per command.
/// </summary>
public sealed class ConnectionStringNormalizer
{
    private readonly Result<string> _app;
    private readonly Result<string> _ops;

    public ConnectionStringNormalizer(IOptions<DatabaseOptions> options)
    {
        var value = options.Value;
        _app = Build(value.AppConnectionString, DbPrincipal.App, value.ConnectTimeoutSeconds);
        _ops = Build(value.OpsConnectionString, DbPrincipal.Ops, value.ConnectTimeoutSeconds);
    }

    public Result<string> GetEffectiveConnectionString(DbPrincipal principal) => principal switch
    {
        DbPrincipal.App => _app,
        DbPrincipal.Ops => _ops,
        _ => Result.Failure<string>(Error.Unexpected(
            "Common.Unexpected", "Unknown database principal."))
    };

    /// <summary>Pure function used by the instance and by tests.</summary>
    public static Result<string> Build(string? raw, DbPrincipal principal, int connectTimeoutSeconds)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Failure<string>(Error.Unexpected(
                "Database.ConnectionStringInvalid", "The database connection string is missing."));
        }

        var applicationName = principal switch
        {
            DbPrincipal.App => "NexusCommerce.App",
            DbPrincipal.Ops => "NexusCommerce.Ops",
            _ => null
        };

        if (applicationName is null)
        {
            return Result.Failure<string>(Error.Unexpected(
                "Common.Unexpected", "Unknown database principal."));
        }

        var builder = TryParse(raw);
        if (builder is null)
        {
            return Result.Failure<string>(Error.Unexpected(
                "Database.ConnectionStringInvalid", "The database connection string is not valid."));
        }

        try
        {
            builder.Enlist = false;
            builder.MultipleActiveResultSets = false;
            builder.ApplicationName = applicationName;
            builder.ConnectTimeout = connectTimeoutSeconds;
            return Result.Success(builder.ConnectionString);
        }
        catch (ArgumentException)
        {
            return Result.Failure<string>(Error.Unexpected(
                "Database.ConnectionStringInvalid", "The database connection settings are not valid."));
        }
    }

    /// <summary>Parses a connection string; null when it is not valid. Never throws, never echoes the value.</summary>
    public static SqlConnectionStringBuilder? TryParse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        try
        {
            return new SqlConnectionStringBuilder(raw);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
    }
}
