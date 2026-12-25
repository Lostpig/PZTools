namespace PZ.FFmpegTool.Tables;

internal static class Tables
{
    public static void InitTables(SQLite.SQLiteConnection conn)
    {
        conn.CreateTable<FfMpegTask>();
        conn.CreateTable<Preset>();
        conn.CreateTable<OutputRule>();
        conn.CreateTable<ConfigRule>();
        conn.CreateTable<VariantTable>();
    }
    public static void ResetTables(SQLite.SQLiteConnection conn)
    {
        conn.DeleteAll<FfMpegTask>();
        conn.DeleteAll<Preset>();
        conn.DeleteAll<OutputRule>();
        conn.DeleteAll<ConfigRule>();
        conn.DeleteAll<VariantTable>();
    }
}
