using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;
using QuanLySach_De03.Helpers;
using QuanLySach_De03.Models;

namespace QuanLySach_De03.Controllers
{
    public class OrderController : Controller
    {
        private string GetMaND() => SessionHelper.GetMaND(Request);

        [CustomAuthorize]
        [HttpGet]
        public ActionResult Checkout() => View();

        [CustomAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(string diaChiGiao, string ghiChu)
        {
            var maND = GetMaND();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Lấy giỏ hàng
                        var gioHang = new List<(string MaSach, int SoLuong, decimal GiaBan)>();
                        using (var cmd = new SqlCommand(
                            @"SELECT gh.MaSach, gh.SoLuong, s.GiaBan
                              FROM tblGioHang gh
                              INNER JOIN tblSach s ON gh.MaSach = s.MaSach
                              WHERE gh.MaND=@MaND", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@MaND", maND);
                            using (var rd = cmd.ExecuteReader())
                                while (rd.Read())
                                    gioHang.Add((
                                        rd["MaSach"].ToString(),
                                        Convert.ToInt32(rd["SoLuong"]),
                                        Convert.ToDecimal(rd["GiaBan"])));
                        }

                        if (gioHang.Count == 0)
                        {
                            TempData["Error"] = "Giỏ hàng rỗng!";
                            tran.Rollback();
                            return RedirectToAction("Index", "Cart");
                        }

                        decimal tongTien = 0;
                        foreach (var g in gioHang) tongTien += g.GiaBan * g.SoLuong;

                        string maDH = "DH" + DateTime.Now.ToString("yyMMddHHmmss");

                        // 2. Insert tblDonHang
                        using (var cmd = new SqlCommand(
                            @"INSERT INTO tblDonHang(MaDH, MaND, TongTien, TrangThai, DiaChiGiao, GhiChu)
                              VALUES(@MaDH, @MaND, @TongTien, N'Chờ xử lý', @DiaChi, @GhiChu)", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@MaDH", maDH);
                            cmd.Parameters.AddWithValue("@MaND", maND);
                            cmd.Parameters.AddWithValue("@TongTien", tongTien);
                            cmd.Parameters.AddWithValue("@DiaChi", (object)diaChiGiao ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@GhiChu", (object)ghiChu ?? DBNull.Value);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. Insert chi tiết + trừ tồn
                        foreach (var g in gioHang)
                        {
                            using (var cmd = new SqlCommand(
                                @"INSERT INTO tblChiTietDonHang(MaDH, MaSach, SoLuong, DonGia)
                                  VALUES(@MaDH, @MaSach, @SL, @DonGia)", conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@MaDH", maDH);
                                cmd.Parameters.AddWithValue("@MaSach", g.MaSach);
                                cmd.Parameters.AddWithValue("@SL", g.SoLuong);
                                cmd.Parameters.AddWithValue("@DonGia", g.GiaBan);
                                cmd.ExecuteNonQuery();
                            }
                            using (var cmd = new SqlCommand(
                                "UPDATE tblSach SET SoLuongTon = SoLuongTon - @SL WHERE MaSach=@MaSach", conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@SL", g.SoLuong);
                                cmd.Parameters.AddWithValue("@MaSach", g.MaSach);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // 4. Xóa giỏ hàng
                        using (var cmd = new SqlCommand("DELETE FROM tblGioHang WHERE MaND=@MaND", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@MaND", maND);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                        TempData["Success"] = "Đặt hàng thành công! Mã đơn: " + maDH;
                        return RedirectToAction("History");
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        TempData["Error"] = "Lỗi: " + ex.Message;
                        return RedirectToAction("Index", "Cart");
                    }
                }
            }
        }

        [CustomAuthorize]
        public ActionResult History()
        {
            var maND = GetMaND();
            var list = new List<tblDonHang>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT * FROM tblDonHang WHERE MaND=@MaND ORDER BY NgayDat DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) list.Add(MapDonHang(rd));
                }
            }
            return View(list);
        }

        [CustomAuthorize]
        public ActionResult Detail(string id)
        {
            tblDonHang dh = null;
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT * FROM tblDonHang WHERE MaDH=@MaDH", conn))
                {
                    cmd.Parameters.AddWithValue("@MaDH", id);
                    using (var rd = cmd.ExecuteReader())
                        if (rd.Read()) dh = MapDonHang(rd);
                }
                if (dh == null) return HttpNotFound();

                using (var cmd = new SqlCommand(
                    @"SELECT ct.*, s.TenSach, s.HinhAnh
                      FROM tblChiTietDonHang ct
                      INNER JOIN tblSach s ON ct.MaSach = s.MaSach
                      WHERE ct.MaDH=@MaDH", conn))
                {
                    cmd.Parameters.AddWithValue("@MaDH", id);
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read())
                            dh.ChiTiet.Add(new tblChiTietDonHang
                            {
                                MaDH = rd["MaDH"].ToString(),
                                MaSach = rd["MaSach"].ToString(),
                                SoLuong = Convert.ToInt32(rd["SoLuong"]),
                                DonGia = Convert.ToDecimal(rd["DonGia"]),
                                TenSach = rd["TenSach"].ToString(),
                                HinhAnh = rd["HinhAnh"] as string
                            });
                }
            }
            return View(dh);
        }

        private tblDonHang MapDonHang(SqlDataReader rd)
        {
            return new tblDonHang
            {
                MaDH = rd["MaDH"].ToString(),
                MaND = rd["MaND"].ToString(),
                NgayDat = Convert.ToDateTime(rd["NgayDat"]),
                TongTien = rd["TongTien"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["TongTien"]),
                TrangThai = rd["TrangThai"].ToString(),
                DiaChiGiao = rd["DiaChiGiao"] as string,
                GhiChu = rd["GhiChu"] as string
            };
        }
    }
}