using System;
using System.Collections.Generic;
namespace QuanLySach_De03.Models
{
    public class tblDonHang
    {
        public string MaDH { get; set; }
        public string MaND { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal? TongTien { get; set; }
        public string TrangThai { get; set; }
        public string DiaChiGiao { get; set; }
        public string GhiChu { get; set; }
        public string HoTen { get; set; }
        public List<tblChiTietDonHang> ChiTiet { get; set; } = new List<tblChiTietDonHang>();
    }

    public class tblChiTietDonHang
    {
        public string MaDH { get; set; }
        public string MaSach { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public string TenSach { get; set; }
        public string HinhAnh { get; set; }
    }
}