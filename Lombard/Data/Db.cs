using System.Data;
using System.Data.OleDb;
using System.IO;

namespace Lombard.Data;

/// <summary>Подключение к Access через OleDb.</summary>
public static class Db
{
    public static string FilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "Lombard.accdb");
    private static string? _provider;

    public static OleDbConnection Open()
    {
        if (!File.Exists(FilePath))
            throw new InvalidOperationException($"Не найден файл базы данных:\n{FilePath}");

        Exception? last = null;
        foreach (var provider in _provider != null ? new[] { _provider } : new[] { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" })
        {
            var connection = new OleDbConnection($"Provider={provider};Data Source={FilePath};");
            try
            {
                connection.Open();
                _provider = provider;
                return connection;
            }
            catch (Exception ex)
            {
                connection.Dispose();
                last = ex;
            }
        }
        var bits = Environment.Is64BitProcess ? "64" : "32";
        throw new InvalidOperationException(
            $"Не удалось открыть базу данных. Программа {bits}-битная: проверьте, что установлен " +
            $"Microsoft Access Database Engine той же разрядности.\n\n{last?.Message}");
    }

    public static DataTable Query(string sql, params object?[] args)
    {
        using var connection = Open();
        using var command = Command(connection, null, sql, args);
        using var adapter = new OleDbDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static void Execute(string sql, params object?[] args)
    {
        using var connection = Open();
        using var command = Command(connection, null, sql, args);
        command.ExecuteNonQuery();
    }

    /// <summary>Несколько запросов как одно действие: либо выполнятся все, либо ни один.</summary>
    public static void Transaction(Action<Tx> action)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            action(new Tx(connection, transaction));
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public class Tx(OleDbConnection connection, OleDbTransaction transaction)
    {
        public int Execute(string sql, params object?[] args)
        {
            using var command = Command(connection, transaction, sql, args);
            return command.ExecuteNonQuery();
        }

        public int NextId(string table, string column)
        {
            using var command = Command(connection, transaction, $"SELECT MAX([{column}]) FROM [{table}]", []);
            var max = command.ExecuteScalar();
            return max is null or DBNull ? 1 : Convert.ToInt32(max) + 1;
        }
    }

    // Параметры в OleDb обозначаются знаком ? и подставляются по порядку (защита от SQL-инъекций).
    private static OleDbCommand Command(OleDbConnection connection, OleDbTransaction? transaction, string sql, object?[] args)
    {
        var command = new OleDbCommand(sql, connection, transaction);
        foreach (var value in args)
        {
            var type = value switch
            {
                int => OleDbType.Integer,
                double => OleDbType.Double,
                decimal => OleDbType.Currency,
                bool => OleDbType.Boolean,
                DateTime => OleDbType.Date,
                _ => OleDbType.VarWChar
            };
            command.Parameters.Add(new OleDbParameter { OleDbType = type, Value = value ?? DBNull.Value });
        }
        return command;
    }
}
