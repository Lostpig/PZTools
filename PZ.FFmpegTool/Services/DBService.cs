using PZ.FFmpegTool.Tables;
using PZ.RxAvalonia.Shared.Service;
using SQLite;

namespace PZ.FFmpegTool.Services;

internal sealed class DBService : IDisposable
{
    public const int DBVersion = 2;
    const string DBVersionKey = "db_version";
    private readonly string _dbPath;
    public SQLiteConnection Conn { get; init; }
    public DBService()
    {
        var root = System.AppDomain.CurrentDomain.BaseDirectory;
        _dbPath = Path.Join(root, "pzffmpegtool.db");

        if (File.Exists(_dbPath))
        {
            Conn = Open();
        }
        else
        {
            Conn = Create();
        }
    }

    private SQLiteConnection Open()
    {
        var conn = new SQLiteConnection(_dbPath);
        var vt = conn.Table<VariantTable>().Where(r => r.Key == DBVersionKey).FirstOrDefault();
        int version = vt != null ? int.Parse(vt.Value) : 0;

        if (version != DBVersion)
        {
            conn.Close();
            conn.Dispose();
            throw new Exception("Not supported db version:" + version);
        }

        return conn;
    }
    private SQLiteConnection Create()
    {
        var conn = new SQLiteConnection(_dbPath);
        Tables.Tables.InitTables(conn);
        conn.Insert(new VariantTable() { Key = DBVersionKey, Value = DBVersion.ToString() });
        return conn;
    }
    public void BackupTo(string backupPath)
    {
        string backupDirPath = Path.GetDirectoryName(backupPath)!;

        if (!Directory.Exists(backupDirPath))
        {
            Directory.CreateDirectory(backupDirPath);
        }

        Conn.Backup(backupPath);
    }
    public void ResetDB()
    {
        Tables.Tables.ResetTables(Conn);
        Conn.Execute("UPDATE SQLITE_SEQUENCE SET SEQ=0 WHERE 1 = 1");
    }

    public void Dispose()
    {
        Conn.Close();
        Conn.Dispose();
    }
}
