using System;
using System.Data.Entity.Infrastructure;
using System.Linq;
using Lap_Trinh_Web_Final_Project.Models;

public class GoogleAccountService
{
    public Account LayHoacTaoTaiKhoanUser(string email, string fullName)
    {
        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        fullName = (fullName ?? string.Empty).Trim();
        if (email.Length == 0) return null;
        if (fullName.Length > 100) fullName = fullName.Substring(0, 100);
        if (fullName.Length == 0) fullName = email.Split('@')[0];

        using (Lap_Trinh_Web_Final_Project_Entities db = new Lap_Trinh_Web_Final_Project_Entities())
        {
            Account account = db.Accounts.FirstOrDefault(x => x.Email == email && x.Role == "user");
            DateTime now = DateTime.Now;

            if (account != null)
            {
                if (account.Status != "active") return null;

                account.IsVerified = true;
                account.UpdatedAt = now;

                User profile = db.Users.FirstOrDefault(x => x.AccountId == account.AccountId);
                if (profile == null)
                {
                    db.Users.Add(new User
                    {
                        AccountId = account.AccountId,
                        FullName = fullName,
                        CreatedAt = now,
                        UpdatedAt = now
                    });
                }
                else if (string.IsNullOrWhiteSpace(profile.FullName))
                {
                    profile.FullName = fullName;
                    profile.UpdatedAt = now;
                }

                db.SaveChanges();
                return account;
            }

            Account createdAccount = new Account
            {
                Email = email,
                PasswordHash = null,
                Role = "user",
                Status = "active",
                IsVerified = true,
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Accounts.Add(createdAccount);
            db.Users.Add(new User
            {
                Account = createdAccount,
                FullName = fullName,
                CreatedAt = now,
                UpdatedAt = now
            });

            try
            {
                db.SaveChanges();
                return createdAccount;
            }
            catch (DbUpdateException ex)
            {
                // Có thể request khác vừa tạo cùng tài khoản; ghi log rồi thử đọc lại bên dưới.
                System.Diagnostics.Trace.TraceWarning(ex.ToString());
            }
        }

        using (Lap_Trinh_Web_Final_Project_Entities retryDb = new Lap_Trinh_Web_Final_Project_Entities())
        {
            Account account = retryDb.Accounts.FirstOrDefault(x => x.Email == email && x.Role == "user");
            return account != null && account.Status == "active" && account.IsVerified ? account : null;
        }
    }
}