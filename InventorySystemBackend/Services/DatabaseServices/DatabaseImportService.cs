using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DatabaseDTOs;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventorySystemBackend.Services.DatabaseServices
{
    public class DatabaseImportService
    {
        private readonly DatabaseContext dbContext;

        public DatabaseImportService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<SqlImportResultDTO> ImportSqlAsync(IFormFile file, CancellationToken ct = default)
        {
            var result = new SqlImportResultDTO();

            try
            {
                using var stream = file.OpenReadStream();
                using var reader = new StreamReader(stream);
                var sql = await reader.ReadToEndAsync(ct);

                if (string.IsNullOrWhiteSpace(sql))
                {
                    result.Success = false;
                    result.Message = "SQL file is empty.";
                    return result;
                }

                await using var connection = (NpgsqlConnection)dbContext.Database.GetDbConnection();
                if (connection.State != System.Data.ConnectionState.Open)
                    await connection.OpenAsync(ct);

                await using var transaction = await connection.BeginTransactionAsync(ct);

                try
                {
                    await using var command = new NpgsqlCommand(sql, connection, transaction);
                    await command.ExecuteNonQueryAsync(ct);

                    await ResetIdentitySequencesAsync(connection, transaction, ct);

                    await transaction.CommitAsync(ct);

                    result.Success = true;
                    result.Message = "SQL import completed successfully.";
                    return result;
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync(ct);

                    result.Success = false;
                    result.Message = "SQL import failed.";
                    result.Errors.Add(ex.Message);
                    return result;
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "SQL import failed before execution.";
                result.Errors.Add(ex.Message);
                return result;
            }
        }

        private async Task ResetIdentitySequencesAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken ct)
        {
            var identityColumns = new List<(string TableName, string ColumnName)>();

            var query = @"
                SELECT table_name, column_name
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND is_identity = 'YES';
            ";

            await using (var cmd = new NpgsqlCommand(query, connection, transaction))
            await using (var reader = await cmd.ExecuteReaderAsync(ct))
            {
                while (await reader.ReadAsync(ct))
                {
                    identityColumns.Add((
                        reader.GetString(0),
                        reader.GetString(1)
                    ));
                }
            }

            foreach (var (tableName, columnName) in identityColumns)
            {
                var maxSql = $@"SELECT MAX({columnName}) FROM {tableName};";

                object? maxValue;
                await using (var maxCmd = new NpgsqlCommand(maxSql, connection, transaction))
                {
                    maxValue = await maxCmd.ExecuteScalarAsync(ct);
                }

                long nextValue = 1;
                bool isCalled = false;

                if (maxValue != null && maxValue != DBNull.Value)
                {
                    nextValue = Convert.ToInt64(maxValue);
                    isCalled = true;
                }

                var resetSql = $@"
                    SELECT setval(
                        pg_get_serial_sequence('{tableName}', '{columnName}'),
                        {nextValue},
                        {(isCalled ? "true" : "false")}
                    );
                ";

                await using var resetCmd = new NpgsqlCommand(resetSql, connection, transaction);
                await resetCmd.ExecuteNonQueryAsync(ct);
            }
        }
    }
}