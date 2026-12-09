namespace PZ.FFmpegTool.Tables;

internal static class Tables
{
    public static void InitTables(SQLite.SQLiteConnection conn)
    {
        conn.CreateTable<FfMpegTask>();
        conn.CreateTable<OutputRule>();
        conn.CreateTable<Preset>();
        conn.CreateTable<PresetRule>();
        conn.CreateTable<VariantTable>();
    }
    public static void ResetTables(SQLite.SQLiteConnection conn)
    {
        conn.DeleteAll<FfMpegTask>();
        conn.DeleteAll<OutputRule>();
        conn.DeleteAll<Preset>();
        conn.DeleteAll<PresetRule>();
        conn.DeleteAll<VariantTable>();
    }
}
