using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using QuanLySach_De03.Helpers;
using QuanLySach_De03.Models;

namespace QuanLySach_De03.Controllers
{
    public class CartController : Controller
    {
        // POST: Ajax thêm sách
        [HttpPost]
        public JsonResult AddToCart(string maSach, int soLuong = 1)
        {
            var maND = SessionHelper.GetMaND(Request);
            if (maND == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập" });

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();

                // Kiểm tra đã có trong giỏ chưa
                int existing = 0, maGH = 0;
                using (var cmd = new SqlCommand(
                    "SELECT MaGH, SoLuong FROM tblGioHang WHERE MaND=@MaND AND MaSach=@MaSach", conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    cmd.Parameters.AddWithValue("@MaSach", maSach);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            maGH = Convert.ToInt32(rd["MaGH"]);
                            existing = Convert.ToInt32(rd["SoLuong"]);
                        }
                    }
                }

                if (maGH == 0)
                {
                    // Insert mới
                    using (var cmd = new SqlCommand(
                        "INSERT INTO tblGioHang(MaND, MaSach, SoLuong) VALUES(@MaND, @MaSach, @SL)", conn))
                    {
                        cmd.Parameters.AddWithValue("@MaND", maND);
                        cmd.Parameters.AddWithValue("@MaSach", maSach);
                        cmd.Parameters.AddWithValue("@SL", soLuong);
                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    // Update số lượng
                    using (var cmd = new SqlCommand(
                        "UPDATE tblGioHang SET SoLuong=@SL WHERE MaGH=@MaGH", conn))
                    {
                        cmd.Parameters.AddWithValue("@SL", existing + soLuong);
                        cmd.Parameters.AddWithValue("@MaGH", maGH);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Đếm tổng
                int total;
                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(SUM(SoLuong),0) FROM tblGioHang WHERE MaND=@MaND", conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    total = Convert.ToInt32(cmd.ExecuteScalar());
                }

                return Json(new { success = true, message = "Đã thêm vào giỏ hàng", total });
            }
        }

        // GET: Trang giỏ hàng
        [CustomAuthorize]
        public ActionResult Index()
        {
            var maND = SessionHelper.GetMaND(Request);
            var list = new List<tblGioHang>();

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT gh.*, s.TenSach, s.HinhAnh, s.GiaBan
                               FROM tblGioHang gh
                               INNER JOIN tblSach s ON gh.MaSach = s.MaSach
                               WHERE gh.MaND=@MaND";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read())
                        {
                            list.Add(new tblGioHang
                            {
                                MaGH = Convert.ToInt32(rd["MaGH"]),
                                MaND = rd["MaND"].ToString(),
                                MaSach = rd["MaSach"].ToString(),
                                SoLuong = Convert.ToInt32(rd["SoLuong"]),
                                NgayThem = Convert.ToDateTime(rd["NgayThem"]),
                                TenSach = rd["TenSach"].ToString(),
                                HinhAnh = rd["HinhAnh"] as string,
                                GiaBan = Convert.ToDecimal(rd["GiaBan"])
                            });
                        }
                }
            }
            ViewBag.CartCount = list.Sum(x => x.SoLuong);
            return View(list);
        }

        [HttpPost]
        public JsonResult UpdateQuantity(string maSach, int soLuong)
        {
            var maND = SessionHelper.GetMaND(Request);
            if (maND == null) return Json(new { success = false });

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = soLuong <= 0
                    ? "DELETE FROM tblGioHang WHERE MaND=@MaND AND MaSach=@MaSach"
                    : "UPDATE tblGioHang SET SoLuong=@SL WHERE MaND=@MaND AND MaSach=@MaSach";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    cmd.Parameters.AddWithValue("@MaSach", maSach);
                    if (soLuong > 0) cmd.Parameters.AddWithValue("@SL", soLuong);
                    cmd.ExecuteNonQuery();
                }

                int total;
                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(SUM(SoLuong),0) FROM tblGioHang WHERE MaND=@MaND", conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    total = Convert.ToInt32(cmd.ExecuteScalar());
                }
                return Json(new { success = true, total });
            }
        }

        [HttpPost]
        public JsonResult RemoveItem(string maSach)
        {
            var maND = SessionHelper.GetMaND(Request);
            if (maND == null) return Json(new { success = false });

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "DELETE FROM tblGioHang WHERE MaND=@MaND AND MaSach=@MaSach", conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    cmd.Parameters.AddWithValue("@MaSach", maSach);
                    cmd.ExecuteNonQuery();
                }

                int total;
                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(SUM(SoLuong),0) FROM tblGioHang WHERE MaND=@MaND", conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    total = Convert.ToInt32(cmd.ExecuteScalar());
                }
                return Json(new { success = true, total });
            }
        }
    }
}