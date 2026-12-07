using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace QuanLySach_De03.Helpers
{
    public class CustomAuthorize : AuthorizeAttribute
    {
        public string Role { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var cookie = httpContext.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (cookie == null) return false;
            var t = FormsAuthentication.Decrypt(cookie.Value);
            if (t == null || t.Expired) return false;
            var data = t.UserData.Split('|');
            if (data.Length < 3) return false;
            if (string.IsNullOrEmpty(Role)) return true;
            return Role.Split(',').Contains(data[2]);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext ctx)
        {
            ctx.Result = new RedirectResult("~/Account/Login");
        }
    }
}