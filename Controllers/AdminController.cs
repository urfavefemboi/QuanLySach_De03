using QuanLySach_De03.Helpers;
using QuanLySach_De03.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;

namespace QuanLySach_De03.Controllers
{
    [CustomAuthorize(Role = "Quản trị viên")]
    public class AdminController : Controller
    {
        // ===== DASHBOARD =====
        public ActionResult Index()
        {
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                ViewBag.TongSach = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM tblSach", conn).ExecuteScalar());
                ViewBag.TongDonHang = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM tblDonHang", conn).ExecuteScalar());
                ViewBag.DoanhThu = Convert.ToDecimal(new SqlCommand(
                    "SELECT ISNULL(SUM(TongTien),0) FROM tblDonHang WHERE TrangThai=N'Đã giao'", conn).ExecuteScalar());
                ViewBag.TongKhach = Convert.ToInt32(new SqlCommand(
                    "SELECT COUNT(*) FROM tblNguoiDung WHERE MaVT='USER'", conn).ExecuteScalar());
            }
            return View();
        }

        // ===== DANH SÁCH SÁCH =====
        public ActionResult Sach()
        {
            var list = new List<tblSach>();
            var theLoais = new List<tblTheLoai>();

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();

                using (var cmd = new SqlCommand("SELECT * FROM tblTheLoai", conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                        theLoais.Add(new tblTheLoai
                        {
                            MaTL = rd["MaTL"].ToString(),
                            TenTL = rd["TenTL"].ToString()
                        });

                string sql = @"SELECT s.*, tl.TenTL, nxb.TenNXB
                       FROM tblSach s
                       LEFT JOIN tblTheLoai tl ON s.MaTL = tl.MaTL
                       LEFT JOIN tblNhaXuatBan nxb ON s.MaNXB = nxb.MaNXB
                       ORDER BY s.MaSach";
                using (var cmd = new SqlCommand(sql, conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) list.Add(HomeController.MapSach(rd));
            }

            ViewBag.TheLoaiList = theLoais;
            return View(list);
        }

        // ===== CREATE =====
        [HttpGet]
        public ActionResult CreateSach()
        {
            LoadDropdown();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateSach(tblSach s)
        {
            try
            {
                // Kiểm tra mã sách đã tồn tại chưa
                using (var conn = DbUtil.GetConnection())
                {
                    conn.Open();
                    using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM tblSach WHERE MaSach=@MaSach", conn))
                    {
                        checkCmd.Parameters.AddWithValue("@MaSach", s.MaSach);
                        int exists = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (exists > 0)
                        {
                            ModelState.AddModelError("MaSach", "Mã sách này đã tồn tại!");
                            LoadDropdown();
                            return View(s);
                        }
                    }

                    string sql = @"INSERT INTO tblSach
                        (MaSach, TenSach, TacGia, MoTa, GiaBan, SoLuongTon, NamXuatBan, HinhAnh, MaTL, MaNXB, TrangThai)
                        VALUES(@MaSach, @TenSach, @TacGia, @MoTa, @GiaBan, @SoLuongTon, @NamXuatBan, @HinhAnh, @MaTL, @MaNXB, @TrangThai)";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaSach", s.MaSach);
                        cmd.Parameters.AddWithValue("@TenSach", s.TenSach);
                        cmd.Parameters.AddWithValue("@TacGia", (object)s.TacGia ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@MoTa", (object)s.MoTa ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@GiaBan", s.GiaBan);
                        cmd.Parameters.AddWithValue("@SoLuongTon", s.SoLuongTon);
                        cmd.Parameters.AddWithValue("@NamXuatBan", (object)s.NamXuatBan ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@HinhAnh", (object)s.HinhAnh ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@MaTL", (object)s.MaTL ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@MaNXB", (object)s.MaNXB ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TrangThai", s.TrangThai);
                        cmd.ExecuteNonQuery();
                    }
                }

                // ✅ Thông báo thành công
                TempData["Success"] = "Thêm sách \"" + s.TenSach + "\" thành công!";
                return RedirectToAction("Sach");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
                LoadDropdown();
                return View(s);
            }
        }

        // ===== EDIT =====
        [HttpGet]
        public ActionResult EditSach(string id)
        {
            tblSach s = null;
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT * FROM tblSach WHERE MaSach=@MaSach", conn))
                {
                    cmd.Parameters.AddWithValue("@MaSach", id);
                    using (var rd = cmd.ExecuteReader())
                        if (rd.Read())
                        {
                            s = new tblSach
                            {
                                MaSach = rd["MaSach"].ToString(),
                                TenSach = rd["TenSach"].ToString(),
                                TacGia = rd["TacGia"] as string,
                                MoTa = rd["MoTa"] as string,
                                GiaBan = Convert.ToDecimal(rd["GiaBan"]),
                                SoLuongTon = Convert.ToInt32(rd["SoLuongTon"]),
                                NamXuatBan = rd["NamXuatBan"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["NamXuatBan"]),
                                HinhAnh = rd["HinhAnh"] as string,
                                MaTL = rd["MaTL"] as string,
                                MaNXB = rd["MaNXB"] as string,
                                TrangThai = Convert.ToBoolean(rd["TrangThai"])
                            };
                        }
                }
            }
            if (s == null) return HttpNotFound();
            LoadDropdown();
            return View(s);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditSach(tblSach s)
        {
            try
            {
                using (var conn = DbUtil.GetConnection())
                {
                    conn.Open();
                    string sql = @"UPDATE tblSach SET
                        TenSach=@TenSach, TacGia=@TacGia, MoTa=@MoTa, GiaBan=@GiaBan,
                        SoLuongTon=@SoLuongTon, NamXuatBan=@NamXuatBan, HinhAnh=@HinhAnh,
                        MaTL=@MaTL, MaNXB=@MaNXB, TrangThai=@TrangThai
                        WHERE MaSach=@MaSach";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@MaSach", s.MaSach);
                        cmd.Parameters.AddWithValue("@TenSach", s.TenSach);
                        cmd.Parameters.AddWithValue("@TacGia", (object)s.TacGia ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@MoTa", (object)s.MoTa ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@GiaBan", s.GiaBan);
                        cmd.Parameters.AddWithValue("@SoLuongTon", s.SoLuongTon);
                        cmd.Parameters.AddWithValue("@NamXuatBan", (object)s.NamXuatBan ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@HinhAnh", (object)s.HinhAnh ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@MaTL", (object)s.MaTL ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@MaNXB", (object)s.MaNXB ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TrangThai", s.TrangThai);
                        cmd.ExecuteNonQuery();
                    }
                }

                // ✅ Thông báo thành công
                TempData["Success"] = "Cập nhật sách \"" + s.TenSach + "\" thành công!";
                return RedirectToAction("Sach");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
                LoadDropdown();
                return View(s);
            }
        }

        // ===== DELETE =====
        [HttpPost]
        public ActionResult DeleteSach(string id)
        {
            try
            {
                string tenSach = id;
                using (var conn = DbUtil.GetConnection())
                {
                    conn.Open();

                    // Lấy tên sách để hiển thị thông báo
                    using (var cmd = new SqlCommand("SELECT TenSach FROM tblSach WHERE MaSach=@MaSach", conn))
                    {
                        cmd.Parameters.AddWithValue("@MaSach", id);
                        var result = cmd.ExecuteScalar();
                        if (result != null) tenSach = result.ToString();
                        else
                        {
                            TempData["Error"] = "Không tìm thấy sách cần xóa!";
                            return RedirectToAction("Sach");
                        }
                    }

                    // Kiểm tra ràng buộc: sách có trong đơn hàng?
                    using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM tblChiTietDonHang WHERE MaSach=@MaSach", conn))
                    {
                        checkCmd.Parameters.AddWithValue("@MaSach", id);
                        int usedInOrder = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (usedInOrder > 0)
                        {
                            TempData["Error"] = "Không thể xóa sách \"" + tenSach + "\" vì đã có trong đơn hàng!";
                            return RedirectToAction("Sach");
                        }
                    }

                    // Kiểm tra sách có trong giỏ hàng?
                    using (var checkCart = new SqlCommand("SELECT COUNT(*) FROM tblGioHang WHERE MaSach=@MaSach", conn))
                    {
                        checkCart.Parameters.AddWithValue("@MaSach", id);
                        int inCart = Convert.ToInt32(checkCart.ExecuteScalar());
                        if (inCart > 0)
                        {
                            TempData["Error"] = "Không thể xóa sách \"" + tenSach + "\" vì đang có trong giỏ hàng!";
                            return RedirectToAction("Sach");
                        }
                    }

                    using (var cmd = new SqlCommand("DELETE FROM tblSach WHERE MaSach=@MaSach", conn))
                    {
                        cmd.Parameters.AddWithValue("@MaSach", id);
                        cmd.ExecuteNonQuery();
                    }
                }

                // ✅ Thông báo thành công
                TempData["Success"] = "Đã xóa sách \"" + tenSach + "\" thành công!";
                return RedirectToAction("Sach");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi xóa: " + ex.Message;
                return RedirectToAction("Sach");
            }
        }

        // ===== ĐƠN HÀNG =====
        public ActionResult DonHang()
        {
            var list = new List<tblDonHang>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT dh.*, nd.HoTen
                               FROM tblDonHang dh
                               LEFT JOIN tblNguoiDung nd ON dh.MaND = nd.MaND
                               ORDER BY dh.NgayDat DESC";
                using (var cmd = new SqlCommand(sql, conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                    {
                        list.Add(new tblDonHang
                        {
                            MaDH = rd["MaDH"].ToString(),
                            MaND = rd["MaND"].ToString(),
                            NgayDat = Convert.ToDateTime(rd["NgayDat"]),
                            TongTien = rd["TongTien"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["TongTien"]),
                            TrangThai = rd["TrangThai"].ToString(),
                            DiaChiGiao = rd["DiaChiGiao"] as string,
                            GhiChu = rd["GhiChu"] as string,
                            HoTen = rd["HoTen"] as string
                        });
                    }
            }
            return View(list);
        }

        [HttpPost]
        public JsonResult UpdateOrderStatus(string maDH, string trangThai)
        {
            try
            {
                using (var conn = DbUtil.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("UPDATE tblDonHang SET TrangThai=@TT WHERE MaDH=@MaDH", conn))
                    {
                        cmd.Parameters.AddWithValue("@TT", trangThai);
                        cmd.Parameters.AddWithValue("@MaDH", maDH);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Cập nhật trạng thái đơn hàng thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // ===== NGƯỜI DÙNG =====
        public ActionResult NguoiDung()
        {
            var list = new List<tblNguoiDung>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT nd.*, vt.TenVT
                               FROM tblNguoiDung nd
                               INNER JOIN tblVaiTro vt ON nd.MaVT = vt.MaVT
                               ORDER BY nd.MaND";
                using (var cmd = new SqlCommand(sql, conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                    {
                        list.Add(new tblNguoiDung
                        {
                            MaND = rd["MaND"].ToString(),
                            HoTen = rd["HoTen"].ToString(),
                            Email = rd["Email"].ToString(),
                            SoDienThoai = rd["SoDienThoai"] as string,
                            DiaChi = rd["DiaChi"] as string,
                            MaVT = rd["MaVT"].ToString(),
                            TenVT = rd["TenVT"].ToString(),
                            TrangThai = Convert.ToBoolean(rd["TrangThai"]),
                            NgayTao = Convert.ToDateTime(rd["NgayTao"])
                        });
                    }
            }
            return View(list);
        }

        // ===== JSON API cho AJAX search =====
        [HttpPost]
        public JsonResult SearchSach(string keyword, string maTL, string trangThai)
        {
            var list = new List<tblSach>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT s.*, tl.TenTL, nxb.TenNXB
                       FROM tblSach s
                       LEFT JOIN tblTheLoai tl ON s.MaTL = tl.MaTL
                       LEFT JOIN tblNhaXuatBan nxb ON s.MaNXB = nxb.MaNXB
                       WHERE 1=1";
                if (!string.IsNullOrEmpty(keyword))
                    sql += " AND (s.TenSach LIKE @Kw OR s.TacGia LIKE @Kw OR s.MaSach LIKE @Kw)";
                if (!string.IsNullOrEmpty(maTL))
                    sql += " AND s.MaTL = @MaTL";
                if (trangThai == "1" || trangThai == "0")
                    sql += " AND s.TrangThai = @TrangThai";
                sql += " ORDER BY s.MaSach";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                        cmd.Parameters.AddWithValue("@Kw", "%" + keyword + "%");
                    if (!string.IsNullOrEmpty(maTL))
                        cmd.Parameters.AddWithValue("@MaTL", maTL);
                    if (trangThai == "1" || trangThai == "0")
                        cmd.Parameters.AddWithValue("@TrangThai", trangThai == "1");

                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) list.Add(HomeController.MapSach(rd));
                }
            }

            var result = list.Select(s => new
            {
                s.MaSach,
                s.TenSach,
                s.TacGia,
                s.HinhAnh,
                GiaBan = s.GiaBan.ToString("N0"),
                s.SoLuongTon,
                s.TenTL,
                s.TrangThai
            });
            return Json(new { data = result, total = list.Count });
        }

        [HttpPost]
        public JsonResult SearchDonHang(string keyword, string trangThai)
        {
            var list = new List<tblDonHang>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT dh.*, nd.HoTen
                       FROM tblDonHang dh
                       LEFT JOIN tblNguoiDung nd ON dh.MaND = nd.MaND
                       WHERE 1=1";
                if (!string.IsNullOrEmpty(keyword))
                    sql += " AND (dh.MaDH LIKE @Kw OR nd.HoTen LIKE @Kw OR dh.MaND LIKE @Kw)";
                if (!string.IsNullOrEmpty(trangThai))
                    sql += " AND dh.TrangThai = @TT";
                sql += " ORDER BY dh.NgayDat DESC";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                        cmd.Parameters.AddWithValue("@Kw", "%" + keyword + "%");
                    if (!string.IsNullOrEmpty(trangThai))
                        cmd.Parameters.AddWithValue("@TT", trangThai);

                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read())
                            list.Add(new tblDonHang
                            {
                                MaDH = rd["MaDH"].ToString(),
                                MaND = rd["MaND"].ToString(),
                                NgayDat = Convert.ToDateTime(rd["NgayDat"]),
                                TongTien = rd["TongTien"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["TongTien"]),
                                TrangThai = rd["TrangThai"].ToString(),
                                DiaChiGiao = rd["DiaChiGiao"] as string,
                                HoTen = rd["HoTen"] as string
                            });
                }
            }

            var result = list.Select(d => new
            {
                d.MaDH,
                d.HoTen,
                NgayDat = d.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                TongTien = (d.TongTien ?? 0).ToString("N0"),
                d.TrangThai,
                d.DiaChiGiao
            });
            return Json(new { data = result, total = list.Count });
        }

        [HttpPost]
        public JsonResult SearchNguoiDung(string keyword, string vaiTro, string trangThai)
        {
            var list = new List<tblNguoiDung>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                string sql = @"SELECT nd.*, vt.TenVT
                       FROM tblNguoiDung nd
                       INNER JOIN tblVaiTro vt ON nd.MaVT = vt.MaVT
                       WHERE 1=1";
                if (!string.IsNullOrEmpty(keyword))
                    sql += " AND (nd.HoTen LIKE @Kw OR nd.Email LIKE @Kw OR nd.MaND LIKE @Kw OR nd.SoDienThoai LIKE @Kw)";
                if (!string.IsNullOrEmpty(vaiTro))
                    sql += " AND nd.MaVT = @MaVT";
                if (trangThai == "1" || trangThai == "0")
                    sql += " AND nd.TrangThai = @TrangThai";
                sql += " ORDER BY nd.MaND";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(keyword))
                        cmd.Parameters.AddWithValue("@Kw", "%" + keyword + "%");
                    if (!string.IsNullOrEmpty(vaiTro))
                        cmd.Parameters.AddWithValue("@MaVT", vaiTro);
                    if (trangThai == "1" || trangThai == "0")
                        cmd.Parameters.AddWithValue("@TrangThai", trangThai == "1");

                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read())
                            list.Add(new tblNguoiDung
                            {
                                MaND = rd["MaND"].ToString(),
                                HoTen = rd["HoTen"].ToString(),
                                Email = rd["Email"].ToString(),
                                SoDienThoai = rd["SoDienThoai"] as string,
                                DiaChi = rd["DiaChi"] as string,
                                MaVT = rd["MaVT"].ToString(),
                                TenVT = rd["TenVT"].ToString(),
                                TrangThai = Convert.ToBoolean(rd["TrangThai"]),
                                NgayTao = Convert.ToDateTime(rd["NgayTao"])
                            });
                }
            }

            var result = list.Select(u => new
            {
                u.MaND,
                u.HoTen,
                u.Email,
                SoDienThoai = u.SoDienThoai ?? "",
                DiaChi = u.DiaChi ?? "",
                u.MaVT,
                u.TenVT,
                u.TrangThai,
                NgayTao = u.NgayTao.ToString("dd/MM/yyyy")
            });
            return Json(new { data = result, total = list.Count });
        }

        // Load dropdown Thể loại, NXB
        private void LoadDropdown()
        {
            var theLoais = new List<tblTheLoai>();
            var nxbs = new List<tblNhaXuatBan>();
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT * FROM tblTheLoai", conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                        theLoais.Add(new tblTheLoai
                        {
                            MaTL = rd["MaTL"].ToString(),
                            TenTL = rd["TenTL"].ToString(),
                            MoTa = rd["MoTa"] as string
                        });
                using (var cmd = new SqlCommand("SELECT * FROM tblNhaXuatBan", conn))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                        nxbs.Add(new tblNhaXuatBan
                        {
                            MaNXB = rd["MaNXB"].ToString(),
                            TenNXB = rd["TenNXB"].ToString(),
                            DiaChi = rd["DiaChi"] as string,
                            SoDienThoai = rd["SoDienThoai"] as string
                        });
            }
            ViewBag.MaTL = new SelectList(theLoais, "MaTL", "TenTL");
            ViewBag.MaNXB = new SelectList(nxbs, "MaNXB", "TenNXB");
        }
    }
}