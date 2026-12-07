using System;
namespace QuanLySach_De03.Models
{
    public class tblNguoiDung
    {
        public string MaND { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string MatKhau { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public string MaVT { get; set; }
        public string TenVT { get; set; }
        public bool TrangThai { get; set; }
        public DateTime NgayTao { get; set; }
    }
}