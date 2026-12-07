using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Runtime.Caching;
using System.Web.Mvc;
using QuanLySach_De03.Helpers;
using QuanLySach_De03.Models;

namespace QuanLySach_De03.Controllers
{
    public class HomeController : Controller
    {
        private const string CacheKeySach = "Home_Sach_Top12";
        private const string CacheKeyTheLoai = "Home_TheLoai";

        // ============================================================
        // TRANG CHỦ + TÌM KIẾM + LỌC THỂ LOẠI
        // ============================================================
        public ActionResult Index(string q = null, string maTL = null)
        {
            // Nếu có q hoặc maTL → truy vấn trực tiếp (không cache)
            // Nếu không → dùng cache TOP 12
            List<tblSach> ds;
            if (!string.IsNullOrWhiteSpace(q) || !string.IsNullOrWhiteSpace(maTL))
            {
                ds = SearchSach(q, maTL);
            }
            else
            {
                ds = GetTop12Cached();
            }

            // Nạp thể loại cho dropdown lọc
            ViewBag.TheLoai = GetTheLoaiCached();
            ViewBag.CurrentQ = q;
            ViewBag.CurrentMaTL = maTL;
            ViewBag.Title = string.IsNullOrWhiteSpace(q) && string.IsNullOrWhiteSpace(maTL)
                ? "Trang chủ"
                : "Kết quả tìm kiếm";

            LoadCartCount();
            return View(ds);
        }

        // ============================================================
        // ACTION TÌM KIẾM RIÊNG (tùy chọn — nếu bạn muốn URL /Home/Search?q=...)
        // ============================================================
        public ActionResult Search(string q, string maTL)
        {
            return RedirectToAction("Index", new { q, maTL });
        }

        // ============================================================
        // CHI TIẾT SÁCH
        // ============================================================
        public ActionResult Detail(string id)
        {
            if (string.IsNullOrEmpty(id)) return HttpNotFound();

            tblSach sach = null;
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                const string sql = @"SELECT s.*, tl.TenTL, nxb.TenNXB
                                     FROM tblSach s
                                     LEFT JOIN tblTheLoai tl ON s.MaTL = tl.MaTL
                                     LEFT JOIN tblNhaXuatBan nxb ON s.MaNXB = nxb.MaNXB
                                     WHERE s.MaSach = @MaSach";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaSach", id);
                    using (var rd = cmd.ExecuteReader())
                        if (rd.Read()) sach = MapSach(rd);
                }
            }

            if (sach == null) return HttpNotFound();

            LoadCartCount();
            return View(sach);
        }

        // ============================================================
        // CHILD ACTION: badge giỏ hàng (layout gọi)
        // ============================================================
        [ChildActionOnly]
        public ActionResult CartBadge()
        {
            return PartialView("_CartBadge", GetCartCount());
        }

        // ============================================================
        // TRUY VẤN SÁCH
        // ============================================================
        private List<tblSach> GetTop12Cached()
        {
            var cache = MemoryCache.Default;
            if (cache.Get(CacheKeySach) is List<tblSach> cached) return cached;

            var ds = new List<tblSach>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                const string sql = @"SELECT TOP 12 s.*, tl.TenTL, nxb.TenNXB
                                     FROM tblSach s
                                     LEFT JOIN tblTheLoai tl ON s.MaTL = tl.MaTL
                                     LEFT JOIN tblNhaXuatBan nxb ON s.MaNXB = nxb.MaNXB
                                     WHERE s.TrangThai = 1
                                     ORDER BY s.TenSach";
                using (var cmd = new SqlCommand(sql, conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) ds.Add(MapSach(rd));
            }
            cache.Set(CacheKeySach, ds, DateTimeOffset.Now.AddMinutes(5));
            return ds;
        }

        private List<tblSach> SearchSach(string q, string maTL)
        {
            var ds = new List<tblSach>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();

                // Xây SQL động an toàn bằng tham số
                var sql = @"SELECT s.*, tl.TenTL, nxb.TenNXB
                            FROM tblSach s
                            LEFT JOIN tblTheLoai tl ON s.MaTL = tl.MaTL
                            LEFT JOIN tblNhaXuatBan nxb ON s.MaNXB = nxb.MaNXB
                            WHERE s.TrangThai = 1";
                if (!string.IsNullOrWhiteSpace(q))
                    sql += @" AND (s.TenSach LIKE @Q OR s.TacGia LIKE @Q
                              OR s.MoTa LIKE @Q OR tl.TenTL LIKE @Q)";
                if (!string.IsNullOrWhiteSpace(maTL))
                    sql += " AND s.MaTL = @MaTL";
                sql += " ORDER BY s.TenSach";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrWhiteSpace(q))
                        cmd.Parameters.AddWithValue("@Q", "%" + q.Trim() + "%");
                    if (!string.IsNullOrWhiteSpace(maTL))
                        cmd.Parameters.AddWithValue("@MaTL", maTL);

                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) ds.Add(MapSach(rd));
                }
            }
            return ds;
        }

        private List<tblTheLoai> GetTheLoaiCached()
        {
            var cache = MemoryCache.Default;
            if (cache.Get(CacheKeyTheLoai) is List<tblTheLoai> cached) return cached;

            var ds = new List<tblTheLoai>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT * FROM tblTheLoai ORDER BY TenTL", conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                        ds.Add(new tblTheLoai
                        {
                            MaTL = rd["MaTL"].ToString(),
                            TenTL = rd["TenTL"].ToString(),
                            MoTa = rd["MoTa"] == DBNull.Value ? null : rd["MoTa"].ToString()
                        });
            }
            cache.Set(CacheKeyTheLoai, ds, DateTimeOffset.Now.AddMinutes(10));
            return ds;
        }

        // ============================================================
        // GIỎ HÀNG
        // ============================================================
        private void LoadCartCount()
        {
            ViewBag.CartCount = GetCartCount();
        }

        private int GetCartCount()
        {
            var maND = SessionHelper.GetMaND(Request);
            if (string.IsNullOrEmpty(maND)) return 0;

            try
            {
                using (var conn = DbUtil.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(
                        "SELECT ISNULL(SUM(SoLuong),0) FROM tblGioHang WHERE MaND = @MaND", conn))
                    {
                        cmd.Parameters.AddWithValue("@MaND", maND);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch { return 0; }
        }

        // ============================================================
        // MAPPING
        // ============================================================
        public static tblSach MapSach(SqlDataReader rd)
        {
            return new tblSach
            {
                MaSach = rd["MaSach"].ToString(),
                TenSach = rd["TenSach"].ToString(),
                TacGia = rd["TacGia"] == DBNull.Value ? null : rd["TacGia"].ToString(),
                MoTa = rd["MoTa"] == DBNull.Value ? null : rd["MoTa"].ToString(),
                GiaBan = Convert.ToDecimal(rd["GiaBan"]),
                SoLuongTon = Convert.ToInt32(rd["SoLuongTon"]),
                NamXuatBan = rd["NamXuatBan"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["NamXuatBan"]),
                HinhAnh = rd["HinhAnh"] == DBNull.Value ? null : rd["HinhAnh"].ToString(),
                MaTL = rd["MaTL"] == DBNull.Value ? null : rd["MaTL"].ToString(),
                MaNXB = rd["MaNXB"] == DBNull.Value ? null : rd["MaNXB"].ToString(),
                TrangThai = Convert.ToBoolean(rd["TrangThai"]),
                TenTL = rd["TenTL"] == DBNull.Value ? null : rd["TenTL"].ToString(),
                TenNXB = rd["TenNXB"] == DBNull.Value ? null : rd["TenNXB"].ToString()
            };
        }
    }
}