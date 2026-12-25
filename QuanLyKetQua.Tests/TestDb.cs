using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Data;

namespace QuanLyKetQua.Tests;

/// <summary>CSDL SQLite trong bộ nhớ, mỗi test một bản riêng, vẫn kiểm tra khóa ngoại và unique.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public AppDbContext Context { get; }

    public TestDb()
    {
        _connection.Open();
        Context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
