using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace HRMS.DAL.Repositories
{
    /// <summary>
    /// Executes strictly validated read-only SELECT queries against the local HRMS database.
    /// </summary>
    public class ReadOnlyQueryRepository : IReadOnlyQueryRepository
    {
        private static readonly Regex SingleQuotedLiteralRegex = new(
            @"'(?:''|[^'])*'",
            RegexOptions.Compiled);

        private static readonly Regex ForbiddenKeywordRegex = new(
            @"\b(INSERT|UPDATE|DELETE|DROP|ALTER|CREATE|TRUNCATE|MERGE|EXEC|EXECUTE|GRANT|REVOKE|DENY|BACKUP|RESTORE|DBCC|OPENROWSET|OPENDATASOURCE|OPENQUERY|OPENXML|BULK|WAITFOR|SHUTDOWN|KILL|RECONFIGURE|INTO|USE|SET)\b|\b(xp|sp)_[A-Za-z0-9_]*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ForbiddenIdentifierRegex = new(
            @"\b(Admins|Users|PasswordResetTokens|__EFMigrationsHistory|INFORMATION_SCHEMA|sys)\b|\b(Password|TokenHash|MeetingPassword|StartUrl)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly HashSet<string> BlockedResultColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            "Password",
            "TokenHash",
            "MeetingPassword",
            "StartUrl"
        };

        private readonly HRMSDbContext _context;

        public ReadOnlyQueryRepository(HRMSDbContext context)
        {
            _context = context;
        }

        public async Task<ReadOnlyQueryResult> ExecuteSelectAsync(
            string sql,
            int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            var normalizedSql = ValidateAndNormalizeSql(sql);
            var boundedMaxRows = Math.Clamp(maxRows, 1, 200);

            var result = new ReadOnlyQueryResult();
            var connection = _context.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;

            if (shouldClose)
            {
                await connection.OpenAsync(cancellationToken);
            }

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = normalizedSql;
                command.CommandType = CommandType.Text;
                command.CommandTimeout = 15;

                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    var columnName = reader.GetName(i);
                    if (BlockedResultColumns.Contains(columnName))
                    {
                        throw new InvalidOperationException($"Access to restricted column '{columnName}' is not allowed.");
                    }

                    result.Columns.Add(columnName);
                }

                while (await reader.ReadAsync(cancellationToken))
                {
                    if (result.Rows.Count >= boundedMaxRows)
                    {
                        result.Truncated = true;
                        break;
                    }

                    var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        var value = await reader.IsDBNullAsync(i, cancellationToken)
                            ? null
                            : reader.GetValue(i);
                        row[result.Columns[i]] = value;
                    }

                    result.Rows.Add(row);
                }
            }
            finally
            {
                if (shouldClose)
                {
                    await connection.CloseAsync();
                }
            }

            return result;
        }

        /// <summary>
        /// Ensures the generated SQL is a single read-only SELECT/WITH statement without comments or sensitive tables/columns.
        /// </summary>
        public static string ValidateAndNormalizeSql(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new InvalidOperationException("SQL query cannot be empty.");
            }

            var trimmed = sql.Trim();
            if (trimmed.EndsWith(';'))
            {
                trimmed = trimmed.TrimEnd(';').TrimEnd();
            }

            if (trimmed.Contains(';'))
            {
                throw new InvalidOperationException("Multiple SQL statements are not allowed.");
            }

            if (trimmed.Contains("--", StringComparison.Ordinal) ||
                trimmed.Contains("/*", StringComparison.Ordinal) ||
                trimmed.Contains("*/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("SQL comments are not allowed.");
            }

            if (!Regex.IsMatch(trimmed, @"^(SELECT|WITH)\b", RegexOptions.IgnoreCase))
            {
                throw new InvalidOperationException("Only SELECT queries are allowed.");
            }

            // Strip string literals before scanning for keywords or sensitive identifiers.
            var withoutLiterals = SingleQuotedLiteralRegex.Replace(trimmed, "''");

            var forbiddenKeywordMatch = ForbiddenKeywordRegex.Match(withoutLiterals);
            if (forbiddenKeywordMatch.Success)
            {
                throw new InvalidOperationException(
                    $"Disallowed SQL keyword '{forbiddenKeywordMatch.Value}' detected.");
            }

            var forbiddenIdentifierMatch = ForbiddenIdentifierRegex.Match(withoutLiterals);
            if (forbiddenIdentifierMatch.Success)
            {
                throw new InvalidOperationException(
                    $"Access to restricted table or column '{forbiddenIdentifierMatch.Value}' is not allowed.");
            }

            return trimmed;
        }
    }
}
