using System;
using System.Data.SqlClient;
using System.Web.Mvc;
using System.Web.Security;
using QuanLySach_De03.Helpers;
using QuanLySach_De03.Models;

namespace QuanLySach_De03.Controllers
{
    public class AccountController : Controller
    {
        // ============================================================
        // ĐĂNG NHẬP
        // ============================================================
        [HttpGet]
        public ActionResult Login()
        {
            if (SessionHelper.IsLoggedIn(Request))
            {
                var role = SessionHelper.GetRole(Request);
                if (role == "Quản trị viên" || role == "ADMIN")
                    return RedirectToAction("Index", "Admin");
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                const string sql = @"SELECT nd.MaND, nd.HoTen, nd.MaVT, vt.TenVT
                                     FROM tblNguoiDung nd
                                     INNER JOIN tblVaiTro vt ON nd.MaVT = vt.MaVT
                                     WHERE nd.Email=@Email AND nd.MatKhau=@MatKhau AND nd.TrangThai=1";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", model.Email);
                    cmd.Parameters.AddWithValue("@MatKhau", model.MatKhau);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                        {
                            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng");
                            return View(model);
                        }

                        string maND = rd["MaND"].ToString();
                        string hoTen = rd["HoTen"].ToString();
                        string maVT = rd["MaVT"].ToString();
                        string tenVT = rd["TenVT"].ToString();
                        rd.Close();

                        // 1. Tạo ticket + ghi cookie
                        var userData = maND + "|" + hoTen + "|" + tenVT;
                        var ticket = new FormsAuthenticationTicket(
                            1, hoTen, DateTime.Now, DateTime.Now.AddMinutes(60),
                            false, userData);
                        Response.Cookies.Add(new System.Web.HttpCookie(
                            FormsAuthentication.FormsCookieName,
                            FormsAuthentication.Encrypt(ticket))
                        {
                            HttpOnly = true
                        });

                        // 2. Set Session để SessionHelper đọc nhanh
                        Session["MaND"] = maND;
                        Session["HoTen"] = hoTen;
                        Session["MaVT"] = maVT;
                        Session["TenVT"] = tenVT;

                        // 3. Ghi log
                        try
                        {
                            using (var logCmd = new SqlCommand(
                                "INSERT INTO tblLog(MaND, HanhDong, IPAddress) VALUES(@MaND, N'Đăng nhập', @IP)", conn))
                            {
                                logCmd.Parameters.AddWithValue("@MaND", maND);
                                logCmd.Parameters.AddWithValue("@IP", Request.UserHostAddress ?? "unknown");
                                logCmd.ExecuteNonQuery();
                            }
                        }
                        catch { }

                        // 4. Redirect theo vai trò
                        if (maVT == "ADMIN")
                            return RedirectToAction("Index", "Admin");
                        return RedirectToAction("Index", "Home");
                    }
                }
            }
        }

        // ============================================================
        // ĐĂNG XUẤT
        // ============================================================
        public ActionResult Logout()
        {
            var maND = SessionHelper.GetMaND(Request);
            if (!string.IsNullOrEmpty(maND))
            {
                try
                {
                    using (var conn = DbUtil.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand(
                            "INSERT INTO tblLog(MaND, HanhDong, IPAddress) VALUES(@MaND, N'Đăng xuất', @IP)", conn))
                        {
                            cmd.Parameters.AddWithValue("@MaND", maND);
                            cmd.Parameters.AddWithValue("@IP", Request.UserHostAddress ?? "unknown");
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                catch { }
            }

            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }

        // ============================================================
        // ĐĂNG KÝ
        // ============================================================
        [HttpGet]
        public ActionResult Register()
        {
            if (SessionHelper.IsLoggedIn(Request))
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();

                // 1. Kiểm tra email đã tồn tại
                using (var check = new SqlCommand(
                    "SELECT COUNT(*) FROM tblNguoiDung WHERE Email=@Email", conn))
                {
                    check.Parameters.AddWithValue("@Email", model.Email);
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    {
                        ModelState.AddModelError("Email", "Email này đã được đăng ký");
                        return View(model);
                    }
                }

                // 2. Sinh MaND tự động: KH + 3 số tăng dần
                string maND;
                using (var gen = new SqlCommand(
                    @"SELECT ISNULL(MAX(CAST(SUBSTRING(MaND, 3, 10) AS INT)), 0) + 1
                      FROM tblNguoiDung
                      WHERE MaND LIKE 'KH%' AND ISNUMERIC(SUBSTRING(MaND, 3, 10)) = 1", conn))
                {
                    var next = Convert.ToInt32(gen.ExecuteScalar());
                    maND = "KH" + next.ToString("D3"); // KH001, KH002...
                }

                // 3. Insert — vai trò mặc định USER
                const string sql = @"INSERT INTO tblNguoiDung
                    (MaND, HoTen, Email, MatKhau, SoDienThoai, DiaChi, MaVT, TrangThai)
                    VALUES(@MaND, @HoTen, @Email, @MatKhau, @SDT, @DiaChi, 'USER', 1)";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    cmd.Parameters.AddWithValue("@HoTen", model.HoTen);
                    cmd.Parameters.AddWithValue("@Email", model.Email);
                    cmd.Parameters.AddWithValue("@MatKhau", model.MatKhau);
                    cmd.Parameters.AddWithValue("@SDT",
                        (object)model.SoDienThoai ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DiaChi",
                        (object)model.DiaChi ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }

                // 4. Ghi log
                try
                {
                    using (var log = new SqlCommand(
                        "INSERT INTO tblLog(MaND, HanhDong, IPAddress) VALUES(@MaND, N'Đăng ký tài khoản', @IP)", conn))
                    {
                        log.Parameters.AddWithValue("@MaND", maND);
                        log.Parameters.AddWithValue("@IP", Request.UserHostAddress ?? "unknown");
                        log.ExecuteNonQuery();
                    }
                }
                catch { }
            }

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        // ============================================================
        // XEM / SỬA THÔNG TIN CÁ NHÂN
        // ============================================================
        [CustomAuthorize]
        [HttpGet]
        public ActionResult Profile()
        {
            var maND = SessionHelper.GetMaND(Request);
            if (string.IsNullOrEmpty(maND)) return RedirectToAction("Login");

            ProfileViewModel vm = null;
            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                const string sql = @"SELECT nd.MaND, nd.HoTen, nd.Email, nd.SoDienThoai,
                                            nd.DiaChi, nd.NgayTao, vt.TenVT
                                     FROM tblNguoiDung nd
                                     LEFT JOIN tblVaiTro vt ON nd.MaVT = vt.MaVT
                                     WHERE nd.MaND=@MaND";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            vm = new ProfileViewModel
                            {
                                MaND = rd["MaND"].ToString(),
                                HoTen = rd["HoTen"].ToString(),
                                Email = rd["Email"].ToString(),
                                SoDienThoai = rd["SoDienThoai"] as string,
                                DiaChi = rd["DiaChi"] as string,
                                TenVT = rd["TenVT"] as string,
                                NgayTao = rd["NgayTao"] == DBNull.Value
                                                ? (DateTime?)null
                                                : Convert.ToDateTime(rd["NgayTao"])
                            };
                        }
                    }
                }
            }

            if (vm == null) return HttpNotFound();
            return View(vm);
        }

        [CustomAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Profile(ProfileViewModel model)
        {
            var maND = SessionHelper.GetMaND(Request);
            if (string.IsNullOrEmpty(maND)) return RedirectToAction("Login");

            // Email không cho sửa
            ModelState.Remove("Email");

            if (!ModelState.IsValid)
            {
                // Nạp lại các trường readonly để view hiển thị đúng
                model.MaND = maND;
                model.Email = GetEmailByMaND(maND);
                model.TenVT = SessionHelper.GetRole(Request);
                return View(model);
            }

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();
                const string sql = @"UPDATE tblNguoiDung
                                     SET HoTen=@HoTen, SoDienThoai=@SDT, DiaChi=@DiaChi
                                     WHERE MaND=@MaND";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@HoTen", model.HoTen);
                    cmd.Parameters.AddWithValue("@SDT",
                        (object)model.SoDienThoai ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DiaChi",
                        (object)model.DiaChi ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    cmd.ExecuteNonQuery();
                }

                // Cập nhật lại Session tên hiển thị nếu có đổi
                Session["HoTen"] = model.HoTen;

                // Cập nhật lại cookie để lần load sau navbar hiện đúng tên mới
                try
                {
                    var ticket = new FormsAuthenticationTicket(
                        1, model.HoTen, DateTime.Now, DateTime.Now.AddMinutes(60),
                        false,
                        maND + "|" + model.HoTen + "|" + SessionHelper.GetRole(Request));
                    Response.Cookies.Add(new System.Web.HttpCookie(
                        FormsAuthentication.FormsCookieName,
                        FormsAuthentication.Encrypt(ticket))
                    {
                        HttpOnly = true
                    });
                }
                catch { }

                try
                {
                    using (var log = new SqlCommand(
                        "INSERT INTO tblLog(MaND, HanhDong, IPAddress) VALUES(@MaND, N'Cập nhật thông tin cá nhân', @IP)", conn))
                    {
                        log.Parameters.AddWithValue("@MaND", maND);
                        log.Parameters.AddWithValue("@IP", Request.UserHostAddress ?? "unknown");
                        log.ExecuteNonQuery();
                    }
                }
                catch { }
            }

            TempData["Success"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("Profile");
        }

        // ============================================================
        // ĐỔI MẬT KHẨU
        // ============================================================
        [CustomAuthorize]
        [HttpGet]
        public ActionResult ChangePassword()
        {
            return View();
        }

        [CustomAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var maND = SessionHelper.GetMaND(Request);
            if (string.IsNullOrEmpty(maND)) return RedirectToAction("Login");

            using (var conn = DbUtil.GetConnection())
            {
                conn.Open();

                // 1. Kiểm tra mật khẩu cũ
                using (var check = new SqlCommand(
                    "SELECT COUNT(*) FROM tblNguoiDung WHERE MaND=@MaND AND MatKhau=@MatKhauCu", conn))
                {
                    check.Parameters.AddWithValue("@MaND", maND);
                    check.Parameters.AddWithValue("@MatKhauCu", model.MatKhauCu);
                    if (Convert.ToInt32(check.ExecuteScalar()) == 0)
                    {
                        ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng");
                        return View(model);
                    }
                }

                // 2. Cập nhật mật khẩu mới
                using (var cmd = new SqlCommand(
                    "UPDATE tblNguoiDung SET MatKhau=@MatKhauMoi WHERE MaND=@MaND", conn))
                {
                    cmd.Parameters.AddWithValue("@MatKhauMoi", model.MatKhauMoi);
                    cmd.Parameters.AddWithValue("@MaND", maND);
                    cmd.ExecuteNonQuery();
                }

                try
                {
                    using (var log = new SqlCommand(
                        "INSERT INTO tblLog(MaND, HanhDong, IPAddress) VALUES(@MaND, N'Đổi mật khẩu', @IP)", conn))
                    {
                        log.Parameters.AddWithValue("@MaND", maND);
                        log.Parameters.AddWithValue("@IP", Request.UserHostAddress ?? "unknown");
                        log.ExecuteNonQuery();
                    }
                }
                catch { }
            }

            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Profile");
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private string GetEmailByMaND(string maND)
        {
            try
            {
                using (var conn = DbUtil.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(
                        "SELECT Email FROM tblNguoiDung WHERE MaND=@MaND", conn))
                    {
                        cmd.Parameters.AddWithValue("@MaND", maND);
                        return cmd.ExecuteScalar() as string;
                    }
                }
            }
            catch { return null; }
        }
    }
}