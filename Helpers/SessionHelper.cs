using System.Web;
using System.Web.Security;

namespace QuanLySach_De03.Helpers
{
    public static class SessionHelper
    {
        // UserData lưu dạng: "MaND|HoTen|TenVT"
        private static string[] GetUserData(HttpRequestBase request)
        {
            // Ưu tiên Session nếu đã set (nhanh hơn, không cần decrypt)
            if (request.RequestContext.HttpContext.Session != null)
            {
                var sMaND = request.RequestContext.HttpContext.Session["MaND"] as string;
                if (!string.IsNullOrEmpty(sMaND))
                {
                    return new[]
                    {
                        sMaND,
                        request.RequestContext.HttpContext.Session["HoTen"] as string ?? "",
                        request.RequestContext.HttpContext.Session["TenVT"] as string ?? ""
                    };
                }
            }

            // Fallback: decrypt cookie
            var cookie = request.Cookies[FormsAuthentication.FormsCookieName];
            if (cookie == null) return null;
            try
            {
                var ticket = FormsAuthentication.Decrypt(cookie.Value);
                if (ticket == null) return null;
                return ticket.UserData.Split('|');
            }
            catch { return null; }
        }

        public static string GetMaND(HttpRequestBase request)
        {
            var parts = GetUserData(request);
            return parts != null && parts.Length > 0 && !string.IsNullOrEmpty(parts[0]) ? parts[0] : null;
        }

        public static string GetDisplayName(HttpRequestBase request, System.Security.Principal.IPrincipal user)
        {
            var parts = GetUserData(request);
            if (parts != null && parts.Length > 1 && !string.IsNullOrEmpty(parts[1]))
                return parts[1];

            return user?.Identity?.IsAuthenticated == true ? user.Identity.Name : "Khách";
        }

        public static string GetRole(HttpRequestBase request)
        {
            var parts = GetUserData(request);
            return parts != null && parts.Length > 2 ? parts[2] : null;
        }

        public static bool IsLoggedIn(HttpRequestBase request)
        {
            return !string.IsNullOrEmpty(GetMaND(request));
        }
    }
}