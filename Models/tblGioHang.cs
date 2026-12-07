using System;
namespace QuanLySach_De03.Models
{
    public class tblGioHang
    {
        public int MaGH { get; set; }
        public string MaND { get; set; }
        public string MaSach { get; set; }
        public int SoLuong { get; set; }
        public DateTime NgayThem { get; set; }
        public string TenSach { get; set; }
        public string HinhAnh { get; set; }
        public decimal GiaBan { get; set; }
    }
}