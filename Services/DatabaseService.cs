using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using QuanLyGiuXe.Models;

namespace QuanLyGiuXe.Services
{
    public class DatabaseService
    {
        // Default connection string - points to LocalDB BaiXe database. Can be overridden by DB_CONNECTION env var.
        private string connectionString = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=BaiXe;Integrated Security=True;";

        // Try several candidate connection strings and return an open SqlConnection.
        private SqlConnection OpenConnection()
        {
            // 1) environment variable override
            string env = Environment.GetEnvironmentVariable("DB_CONNECTION");

            // 2) attempt to read appsettings.Development.json (developer-specific) and appsettings.json
            string devCs = null;
            string fileCs = null;

            try
            {
                var devText = System.IO.File.ReadAllText("appsettings.Development.json");
                devCs = ExtractDefaultConnection(devText);
            }
            catch { }

            try
            {
                var text = System.IO.File.ReadAllText("appsettings.json");
                fileCs = ExtractDefaultConnection(text);
            }
            catch { }

            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(env)) candidates.Add(env);
            if (!string.IsNullOrWhiteSpace(devCs)) candidates.Add(devCs);
            if (!string.IsNullOrWhiteSpace(fileCs)) candidates.Add(fileCs);
            if (!string.IsNullOrWhiteSpace(connectionString)) candidates.Add(connectionString);
            candidates.Add("Server=(localdb)\\MSSQLLocalDB;Database=BaiXe;Trusted_Connection=True;");
            candidates.Add("Server=.\\SQLEXPRESS;Database=BaiXe;Trusted_Connection=True;");

            var errors = new List<string>();
            foreach (var cs in candidates)
            {
                if (string.IsNullOrWhiteSpace(cs))
                    continue;

                try
                {
                    var conn = new SqlConnection(cs);
                    conn.Open();
                    connectionString = cs;
                    return conn;
                }
                catch (Exception ex)
                {
                    errors.Add($"{cs} -> {ex.Message}");
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("Unable to open a SQL connection. Tried candidates:");
            foreach (var e in errors) sb.AppendLine(e);
            sb.AppendLine("Set DB_CONNECTION env var or update appsettings.Development.json/appsettings.json to a valid connection string.");
            throw new InvalidOperationException(sb.ToString());
        }

        private static string ExtractDefaultConnection(string jsonText)
        {
            if (string.IsNullOrWhiteSpace(jsonText)) return null;
            try
            {
                // very small JSON parse without newtonsoft: look for "ConnectionStrings" and "DefaultConnection"
                var idx = jsonText.IndexOf("\"ConnectionStrings\"");
                if (idx < 0) return null;

                var sub = jsonText.Substring(idx);
                var idx2 = sub.IndexOf("\"DefaultConnection\"");
                if (idx2 < 0) return null;

                var sub2 = sub.Substring(idx2);
                var colon = sub2.IndexOf(':');
                if (colon < 0) return null;

                var after = sub2.Substring(colon + 1);
                var firstQuote = after.IndexOf('"');
                if (firstQuote < 0) return null;
                var rest = after.Substring(firstQuote + 1);
                var endQuote = rest.IndexOf('"');
                if (endQuote < 0) return null;
                var value = rest.Substring(0, endQuote);
                return value.Replace("\\\\", "\\");
            }
            catch
            {
                return null;
            }
        }

        public void ThemXe(string bienSo, string anhXe, string uid)
        {
            using (var conn = OpenConnection())
            {
                string sql =
                    "INSERT INTO XeTrongBai (cardUID, BienSo, ThoiGianVao, AnhXe) VALUES (@uid, @BienSo, @Time, @Anh)";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", uid);
                    cmd.Parameters.AddWithValue("@BienSo", bienSo);
                    cmd.Parameters.AddWithValue("@Time", DateTime.Now);
                    cmd.Parameters.AddWithValue("@Anh", anhXe);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        public DataTable LayXeTrongBai()
        {
            using (var conn = OpenConnection())
            {
                string sql = "SELECT * FROM XeTrongBai";

                SqlDataAdapter adapter = new SqlDataAdapter(sql, conn);
                DataTable table = new DataTable();

                adapter.Fill(table);

                return table;
            }
        }
        public void XoaXe(string bienSo)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string sql = "DELETE FROM XeTrongBai WHERE BienSo = @bienSo";

                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@bienSo", bienSo);

                cmd.ExecuteNonQuery();
            }
        }
        public void LuuLichSu(string bienSo, DateTime vao, DateTime ra, double tien, string anhXe)
        {
            using (var conn = OpenConnection())
            {
                string sql = "INSERT INTO LichSuXe (BienSo, ThoiGianVao, ThoiGianRa, Tien, AnhXe) VALUES (@bs,@vao,@ra,@tien,@anh)";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@bs", bienSo);
                    cmd.Parameters.AddWithValue("@vao", vao);
                    cmd.Parameters.AddWithValue("@ra", ra);
                    cmd.Parameters.AddWithValue("@tien", tien);
                    cmd.Parameters.AddWithValue("@anh", anhXe);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<LichSuXe> LayLichSu()
        {
            List<LichSuXe> list = new List<LichSuXe>();

            using (var conn = OpenConnection())
            {
                string query = "SELECT BienSo, ThoiGianVao, ThoiGianRa, Tien FROM LichSuXe";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new LichSuXe
                        {
                            BienSo = reader["BienSo"].ToString(),
                            ThoiGianVao = Convert.ToDateTime(reader["ThoiGianVao"]),
                            ThoiGianRa = Convert.ToDateTime(reader["ThoiGianRa"]),
                            Tien = Convert.ToDouble(reader["Tien"])
                        });
                    }
                }
            }

            return list;
        }
        public bool CheckCardExists(string uid)
        {
            using (var conn = OpenConnection())
            {
                string sql = "SELECT COUNT(*) FROM RFIDCards WHERE CardUID = @uid";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", uid);
                    return (int)cmd.ExecuteScalar() > 0;
                }
            }
        }

        public string LayBienSoTuUID(string uid)
        {
            if (string.IsNullOrWhiteSpace(uid))
                return string.Empty;

            using (var conn = OpenConnection())
            {
                string query = "SELECT BienSo FROM RFIDCards WHERE CardUID = @uid";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", uid);
                    var result = cmd.ExecuteScalar();
                    return result?.ToString() ?? string.Empty;
                }
            }
        }

        public void ThemThe(string uid, string bienSo, string loaiThe)
        {
            if (string.IsNullOrWhiteSpace(uid))
                throw new ArgumentException("uid must be provided", nameof(uid));

            using (var conn = OpenConnection())
            {
                string query = "INSERT INTO RFIDCards(CardUID,BienSo,LoaiThe,CreatedAt,Status) VALUES(@uid,@bs,@lt,GETDATE(),1)";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", uid);
                    cmd.Parameters.AddWithValue("@bs", string.IsNullOrWhiteSpace(bienSo) ? (object)DBNull.Value : bienSo);
                    cmd.Parameters.AddWithValue("@lt", string.IsNullOrWhiteSpace(loaiThe) ? (object)DBNull.Value : loaiThe);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        
    }
}
