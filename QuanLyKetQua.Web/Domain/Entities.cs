namespace QuanLyKetQua.Web.Domain;

public class ThiSinh
{
    public int Id { get; set; }
    public string MaThiSinh { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateOnly NgaySinh { get; set; }
    public string GioiTinh { get; set; } = "";
    public string CCCD { get; set; } = "";
    public string? Email { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Lop { get; set; }
    public List<KetQuaThi> KetQuaThis { get; set; } = [];
}

public class ChungChi
{
    public int Id { get; set; }
    public string MaChungChi { get; set; } = "";
    public string TenChungChi { get; set; } = "";
    public string NgonNgu { get; set; } = "";
    public string Bac { get; set; } = "";
    public decimal DiemDat { get; set; }
    public List<KyThi> KyThis { get; set; } = [];
}

public class KyThi
{
    public int Id { get; set; }
    public string MaKyThi { get; set; } = "";
    public string TenKyThi { get; set; } = "";
    public DateOnly NgayThi { get; set; }
    public string? DiaDiem { get; set; }
    public int ChungChiId { get; set; }
    public ChungChi ChungChi { get; set; } = null!;
    public List<KetQuaThi> KetQuaThis { get; set; } = [];
}

public class KetQuaThi
{
    public int Id { get; set; }
    public string MaKetQua { get; set; } = "";
    public int ThiSinhId { get; set; }
    public ThiSinh ThiSinh { get; set; } = null!;
    public int KyThiId { get; set; }
    public KyThi KyThi { get; set; } = null!;
    public decimal Nghe { get; set; }
    public decimal Noi { get; set; }
    public decimal Doc { get; set; }
    public decimal Viet { get; set; }
    public decimal DiemTrungBinh { get; set; }
    public string XepLoai { get; set; } = "";
    public string? GhiChu { get; set; }

    public const string Dat = "Đạt";
    public const string KhongDat = "Không đạt";

    /// <summary>Trung bình 4 kỹ năng, làm tròn đến 0,5 (kiểu VSTEP), rồi so với điểm đạt của chứng chỉ.</summary>
    public void TinhDiem(decimal diemDat)
    {
        DiemTrungBinh = Math.Round((Nghe + Noi + Doc + Viet) / 4 * 2, MidpointRounding.AwayFromZero) / 2;
        XepLoai = DiemTrungBinh >= diemDat ? Dat : KhongDat;
    }
}
