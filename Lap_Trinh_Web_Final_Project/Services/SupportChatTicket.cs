using System;
using System.Text;
using System.Web.Security;

namespace Lap_Trinh_Web_Final_Project.Services
{
    public sealed class SupportChatIdentity
    {
        public long UserId
        {
            get; set;
        }
        public string Role
        {
            get; set;
        }
    }

    public static class SupportChatTicket
    {
        private const string Purpose = "LapTrinhWeb.SupportChat.Auth.v1";

        public static string Create(long userId, string role)
        {
            if (userId <= 0 || (role != "Customer" && role != "Admin"))
                throw new ArgumentException("Danh tính tư vấn không hợp lệ.");

            string payload = userId + "|" + role + "|" +
                DateTime.UtcNow.AddMinutes(20).Ticks;

            byte[] protectedBytes =
                MachineKey.Protect(Encoding.UTF8.GetBytes(payload), Purpose);

            return Convert.ToBase64String(protectedBytes);
        }

        public static SupportChatIdentity Read(string token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 2048)
                return null;

            try
            {
                byte[] protectedBytes = Convert.FromBase64String(token);
                byte[] raw = MachineKey.Unprotect(protectedBytes, Purpose);
                if (raw == null) return null;

                string[] fields = Encoding.UTF8.GetString(raw).Split('|');
                long userId;
                long expires;

                if (fields.Length != 3 ||
                    !long.TryParse(fields[0], out userId) ||
                    !long.TryParse(fields[2], out expires) ||
                    userId <= 0 ||
                    (fields[1] != "Customer" && fields[1] != "Admin") ||
                    DateTime.UtcNow.Ticks > expires)
                    return null;

                return new SupportChatIdentity
                {
                    UserId = userId,
                    Role = fields[1]
                };
            }
            catch
            {
                return null;
            }
        }
    }
}