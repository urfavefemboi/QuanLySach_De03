using System.Configuration;
using System.Data.SqlClient;

namespace QuanLySach_De03.Helpers
{
    public static class DbUtil
    {
        public static SqlConnection GetConnection()
        {
            var connStr = ConfigurationManager.ConnectionStrings["QLSachConnectionString"].ConnectionString;
            return new SqlConnection(connStr);
        }
    }
}