using HugoUtils.Core.Data;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Reads and cleans the databases of the assistants.
/// </summary>
internal static class ChatDatabase
{
    // Tables and columns change in each version, so they are found by name instead of having a fixed list.
    private const string ReferencesQuery = """
        SELECT tables.name, columns.name
        FROM sqlite_master AS tables JOIN pragma_table_info(tables.name) AS columns
        WHERE tables.type = 'table' AND (
            columns.name IN ('thread_id', 'session_id', 'session_uri', 'chat_uri', 'owner_session_uri', 'rollout')
            OR (columns.name = 'id' AND tables.name IN ('threads', 'sessions')))
        """;

    /// <summary>
    /// Runs a query on a database that may not exist or may have a different structure.
    /// </summary>
    /// <param name="path">Path of the database.</param>
    /// <param name="sql">Query to run.</param>
    /// <returns>Rows, or nothing if the query cannot run.</returns>
    public static List<string[]> Read(string path, string sql)
    {
        try
        {
            using SqliteDatabase database = new(path);
            return database.Query(sql);
        }
        catch (IOException)
        {
            return [];
        }
    }

    /// <summary>
    /// Deletes every row that belongs to the chats.
    /// </summary>
    /// <param name="path">Path of the database.</param>
    /// <param name="ids">Identifiers of the chats.</param>
    /// <exception cref="IOException">The database is in use.</exception>
    public static void Delete(string path, IReadOnlySet<string> ids)
    {
        using SqliteDatabase database = new(path);
        database.Query("PRAGMA foreign_keys = ON");

        // Overwrite the deleted rows with zeros, so the text of the chats cannot be recovered from the file.
        database.Query("PRAGMA secure_delete = ON");
        List<string[]> references = database.Query(ReferencesQuery);
        database.RunTransaction(() =>
        {
            database.Query("PRAGMA defer_foreign_keys = ON");
            foreach (string[] reference in references)
            {
                foreach (string id in ids)
                {
                    database.Query($"DELETE FROM \"{reference[0]}\" WHERE instr(\"{reference[1]}\", ?) > 0", id);
                }
            }
        });
    }
}
