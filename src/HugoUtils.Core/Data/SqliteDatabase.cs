using System.Runtime.InteropServices;
using HugoUtils.Core.Interop;

namespace HugoUtils.Core.Data;

/// <summary>
/// Small access to SQLite files that uses the library included in Windows.
/// </summary>
internal sealed class SqliteDatabase : IDisposable
{
    private const int OpenReadWrite = 0x2;
    private const int OpenCreate = 0x4;
    private const int RowReady = 100;
    private const int Finished = 101;
    private const int TimeoutMilliseconds = 2000;

    private readonly nint _database;

    /// <summary>
    /// Opens a database.
    /// </summary>
    /// <param name="path">Path of the file.</param>
    /// <param name="create">Whether the file is created if it does not exist.</param>
    /// <exception cref="IOException">The file cannot be opened.</exception>
    public SqliteDatabase(string path, bool create = false)
    {
        int result = SqliteMethods.Open(path, out _database, OpenReadWrite | (create ? OpenCreate : 0), 0);
        if (result != 0)
        {
            IOException exception = CreateError();
            Dispose();
            throw exception;
        }

        _ = SqliteMethods.SetTimeout(_database, TimeoutMilliseconds);
    }

    /// <summary>
    /// Runs a statement and reads its rows as text.
    /// </summary>
    /// <param name="sql">Statement, with a question mark for each value.</param>
    /// <param name="values">Values of the statement.</param>
    /// <returns>Rows, with an empty text for each null value.</returns>
    /// <exception cref="IOException">The database is in use or the statement is not valid.</exception>
    public List<string[]> Query(string sql, params ReadOnlySpan<string> values)
    {
        Check(SqliteMethods.Prepare(_database, sql, -1, out nint statement, 0));
        try
        {
            for (int index = 0; index < values.Length; index++)
            {
                Check(SqliteMethods.BindText(statement, index + 1, values[index], -1, SqliteMethods.CopyText));
            }

            List<string[]> rows = [];
            int result;
            while ((result = SqliteMethods.Step(statement)) == RowReady)
            {
                rows.Add(ReadRow(statement));
            }

            Check(result == Finished ? 0 : result);
            return rows;
        }
        finally
        {
            _ = SqliteMethods.Complete(statement);
        }
    }

    /// <summary>
    /// Applies several changes together, or none if one of them fails.
    /// </summary>
    /// <param name="changes">Changes to apply.</param>
    public void RunTransaction(Action changes)
    {
        Query("BEGIN IMMEDIATE");
        try
        {
            changes();
            Query("COMMIT");
        }
        catch (IOException)
        {
            Query("ROLLBACK");
            throw;
        }
    }

    /// <inheritdoc />
    public void Dispose() => _ = SqliteMethods.Close(_database);

    private static string[] ReadRow(nint statement)
    {
        string[] row = new string[SqliteMethods.GetColumnCount(statement)];
        for (int column = 0; column < row.Length; column++)
        {
            row[column] = Marshal.PtrToStringUTF8(SqliteMethods.GetText(statement, column)) ?? "";
        }

        return row;
    }

    private void Check(int result)
    {
        if (result != 0)
        {
            throw CreateError();
        }
    }

    private IOException CreateError() => new($"SQLite: {Marshal.PtrToStringUTF8(SqliteMethods.GetError(_database))}");
}
