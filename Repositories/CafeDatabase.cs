using System.Data.Common;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace MocCafe.Repositories;

public sealed class CafeDatabase : IDisposable
{
    private readonly string? _connection;
    private readonly SqliteConnection? _demo;

    public CafeDatabase(string connection)
    {
        _connection = connection;
        if (Read(db => db.Count($"SELECT COUNT(*) FROM PhienBan WHERE Id=2")) != 1)
            throw new InvalidOperationException("Cần nâng cấp database lên phiên bản 2.");
    }

    public CafeDatabase()
    {
        _demo = new SqliteConnection("Data Source=:memory:");
        _demo.Open();
        using var command = _demo.CreateCommand();
        command.CommandText = Script("Demo.sql") + Script("MySql.Seed.sql").Replace("USE moccafe;", "")
            .Replace("START TRANSACTION;", "BEGIN;") + """
            UPDATE Mon SET GiaL=Gia+5000;
            UPDATE NguyenLieu SET LaDuong=1 WHERE Id=4;
            UPDATE CongThuc SET DinhLuongL=(DinhLuong*5+3)/4;
            INSERT INTO CongThuc SELECT Id,4,20,30 FROM Mon;
            INSERT INTO CongThuc SELECT Id,7,1,1 FROM Mon;
            INSERT INTO Topping VALUES(1,'Trân châu',5000,5,30,1);
            INSERT INTO Ban(KhuVuc,Ten) VALUES ('Tầng 1','Bàn 01'),('Tầng 1','Bàn 02'),('Tầng 1','Bàn 03'),
                ('Tầng 1','Bàn 04'),('Tầng 2','Bàn 05'),('Tầng 2','Bàn 06');
            """;
        command.ExecuteNonQuery();
    }

    public bool IsDemo => _demo != null;

    private static string Script(string name)
    {
        using var reader = new StreamReader(typeof(CafeDatabase).Assembly
            .GetManifestResourceStream("MocCafe.Database." + name)!);
        return reader.ReadToEnd();
    }

    internal T Read<T>(Func<Sql, T> read) => Run(read, false);
    internal void Write(Action<Sql> change) => Run(db => { change(db); return true; }, true);

    private T Run<T>(Func<Sql, T> action, bool write)
    {
        try
        {
            using var mysql = IsDemo ? null : new MySqlConnection(_connection);
            mysql?.Open();
            DbConnection connection = (DbConnection?)mysql ?? _demo!;
            // Gộp các lệnh SQL vào một giao dịch. Lỗi trước khi Commit thì bỏ hết thay đổi của lần này.
            using var transaction = connection.BeginTransaction();
            var db = new Sql(connection, transaction);
            // Một quán dùng chung khóa ghi để tránh hai quầy cùng thu một bàn hoặc mở hai ca.
            if (write && db.Execute($"UPDATE PhienBan SET LanGhi=LanGhi+1 WHERE Id=2") != 1)
                throw new InvalidOperationException("Chưa nâng cấp database.");
            var result = action(db);
            transaction.Commit();
            return result;
        }
        catch (DbException ex)
        {
            string message = ex switch
            {
                MySqlException { Number: 1062 } or SqliteException { SqliteErrorCode: 19 }
                    => "Dữ liệu đã tồn tại. Kiểm tra lại tên, mã hoặc số điện thoại.",
                MySqlException { Number: 1045 } => "Sai tài khoản hoặc mật khẩu MySQL. Kiểm tra appsettings.Local.json.",
                MySqlException { Number: 1146 or 1054 } => "Cần chạy MySql.UpgradeV2.sql và MySql.Grants.sql.",
                MySqlException { Number: 1142 or 1143 } => "Thiếu quyền truy cập. Kiểm tra MySql.Grants.sql.",
                _ => $"Lỗi cơ sở dữ liệu ({ex.ErrorCode}). Kiểm tra kết nối và lịch sử trước khi thử lại."
            };
            throw new InvalidOperationException(message, ex);
        }
    }

    public void Dispose() => _demo?.Dispose();
}

internal sealed class Sql(DbConnection connection, DbTransaction transaction)
{
    private DbCommand Command(FormattableString query)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        // Ví dụ WHERE Id={id} sẽ thành WHERE Id=@p0, còn giá trị id được gửi riêng.
        var names = new string[query.ArgumentCount];
        for (int i = 0; i < names.Length; i++)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = names[i] = "@p" + i;
            parameter.Value = query.GetArgument(i) ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
        command.CommandText = string.Format(CultureInfo.InvariantCulture, query.Format, names);
        return command;
    }

    public List<T> List<T>(FormattableString query, Func<DbDataReader, T> map)
    {
        using var command = Command(query);
        using var reader = command.ExecuteReader();
        var result = new List<T>();
        while (reader.Read()) result.Add(map(reader));
        return result;
    }

    public int Count(FormattableString query)
    {
        using var command = Command(query);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int Execute(FormattableString query)
    {
        using var command = Command(query);
        return command.ExecuteNonQuery();
    }

    public int Insert(FormattableString query)
    {
        using var command = Command(query);
        command.ExecuteNonQuery();
        return command is MySqlCommand mysql ? checked((int)mysql.LastInsertedId) : Count($"SELECT last_insert_rowid()");
    }
}
