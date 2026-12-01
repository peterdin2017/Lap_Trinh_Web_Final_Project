using Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels.Account;
using Lap_Trinh_Web_Final_Project.Models;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using System.Web.Security;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.Controllers
{
    public class AccountController : Controller
    {
        private readonly Lap_Trinh_Web_Final_Project_Entities db =
            new Lap_Trinh_Web_Final_Project_Entities();

        [HttpGet]
        public ActionResult Addresses()
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            var model = new AccountAddressesViewModel
            {
                Addresses = db.Database.SqlQuery<AccountAddressViewModel>(
                    @"SELECT AddressId,
                             RecipientName AS ReceiverName,
                             Phone, StreetAddress, Province, District,
                             Ward, IsDefault
                      FROM UserAddresses
                      WHERE AccountId = @accountId
                      ORDER BY IsDefault DESC, CreatedAt DESC, AddressId DESC",
                    new SqlParameter("@accountId", accountId)
                ).ToList()
            };

            return View(
                "~/Areas/Store/Views/Account/Addresses.cshtml",
                model);
        }

        [HttpGet]
        public ActionResult CreateAddress()
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            return View(
                "~/Areas/Store/Views/Account/CreateAddress.cshtml",
                new AccountAddressViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateAddress(AccountAddressViewModel model)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            if (model == null)
                model = new AccountAddressViewModel();

            ValidateAddress(model);

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = FirstModelError();
                return View(
                    "~/Areas/Store/Views/Account/CreateAddress.cshtml",
                    model);
            }

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int addressCount = db.Database.SqlQuery<int>(
                        @"SELECT COUNT(1)
                          FROM UserAddresses
                          WHERE AccountId = @accountId",
                        new SqlParameter("@accountId", accountId)
                    ).Single();

                    bool makeDefault = model.IsDefault || addressCount == 0;

                    if (makeDefault)
                    {
                        db.Database.ExecuteSqlCommand(
                            @"UPDATE UserAddresses
                              SET IsDefault = 0
                              WHERE AccountId = @accountId",
                            new SqlParameter("@accountId", accountId));
                    }

                    db.Database.ExecuteSqlCommand(
                        @"INSERT INTO UserAddresses
                            (AccountId, RecipientName, Phone, Province,
                             District, Ward, StreetAddress, IsDefault, CreatedAt)
                          VALUES
                            (@accountId, @name, @phone, @province,
                             @district, @ward, @street, @isDefault, GETDATE())",
                        new SqlParameter("@accountId", accountId),
                        new SqlParameter("@name", model.ReceiverName.Trim()),
                        new SqlParameter("@phone", model.Phone.Trim()),
                        new SqlParameter("@province", model.Province.Trim()),
                        new SqlParameter("@district", model.District.Trim()),
                        new SqlParameter("@ward", model.Ward.Trim()),
                        new SqlParameter("@street", model.StreetAddress.Trim()),
                        new SqlParameter("@isDefault", makeDefault));

                    transaction.Commit();
                    TempData["Success"] = "Đã thêm địa chỉ nhận hàng.";
                    return RedirectToAction("Addresses");
                }
                catch
                {
                    transaction.Rollback();
                    ViewBag.ErrorMessage =
                        "Không thể lưu địa chỉ. Vui lòng thử lại.";

                    return View(
                        "~/Areas/Store/Views/Account/CreateAddress.cshtml",
                        model);
                }
            }
        }

        [HttpGet]
        public ActionResult EditAddress(long id)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            var model = db.Database.SqlQuery<AccountAddressViewModel>(
                @"SELECT AddressId,
                         RecipientName AS ReceiverName,
                         Phone, StreetAddress, Province, District,
                         Ward, IsDefault
                  FROM UserAddresses
                  WHERE AddressId = @addressId
                    AND AccountId = @accountId",
                new SqlParameter("@addressId", id),
                new SqlParameter("@accountId", accountId)
            ).FirstOrDefault();

            if (model == null)
            {
                TempData["Error"] = "Không tìm thấy địa chỉ.";
                return RedirectToAction("Addresses");
            }

            return View(
                "~/Areas/Store/Views/Account/EditAddress.cshtml",
                model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditAddress(long id, AccountAddressViewModel model)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            if (model == null)
                model = new AccountAddressViewModel();

            model.AddressId = id;
            ValidateAddress(model);

            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = FirstModelError();
                return View(
                    "~/Areas/Store/Views/Account/EditAddress.cshtml",
                    model);
            }

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int owned = db.Database.SqlQuery<int>(
                        @"SELECT COUNT(1)
                          FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", id),
                        new SqlParameter("@accountId", accountId)
                    ).Single();

                    if (owned == 0)
                        throw new InvalidOperationException("Không tìm thấy địa chỉ.");

                    bool makeDefault = model.IsDefault;

                    if (makeDefault)
                    {
                        db.Database.ExecuteSqlCommand(
                            @"UPDATE UserAddresses
                              SET IsDefault = 0
                              WHERE AccountId = @accountId",
                            new SqlParameter("@accountId", accountId));
                    }

                    db.Database.ExecuteSqlCommand(
                        @"UPDATE UserAddresses
                          SET RecipientName = @name,
                              Phone = @phone,
                              Province = @province,
                              District = @district,
                              Ward = @ward,
                              StreetAddress = @street,
                              IsDefault = @isDefault,
                              UpdatedAt = GETDATE()
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@name", model.ReceiverName.Trim()),
                        new SqlParameter("@phone", model.Phone.Trim()),
                        new SqlParameter("@province", model.Province.Trim()),
                        new SqlParameter("@district", model.District.Trim()),
                        new SqlParameter("@ward", model.Ward.Trim()),
                        new SqlParameter("@street", model.StreetAddress.Trim()),
                        new SqlParameter("@isDefault", makeDefault),
                        new SqlParameter("@addressId", id),
                        new SqlParameter("@accountId", accountId));

                    transaction.Commit();
                    TempData["Success"] = "Đã cập nhật địa chỉ nhận hàng.";
                    return RedirectToAction("Addresses");
                }
                catch
                {
                    transaction.Rollback();
                    ViewBag.ErrorMessage =
                        "Không thể cập nhật địa chỉ. Vui lòng thử lại.";

                    return View(
                        "~/Areas/Store/Views/Account/EditAddress.cshtml",
                        model);
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetDefaultAddress(long addressId)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int owned = db.Database.SqlQuery<int>(
                        @"SELECT COUNT(1)
                          FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId)
                    ).Single();

                    if (owned == 0)
                        throw new InvalidOperationException("Không tìm thấy địa chỉ.");

                    db.Database.ExecuteSqlCommand(
                        @"UPDATE UserAddresses
                          SET IsDefault = 0
                          WHERE AccountId = @accountId",
                        new SqlParameter("@accountId", accountId));

                    db.Database.ExecuteSqlCommand(
                        @"UPDATE UserAddresses
                          SET IsDefault = 1,
                              UpdatedAt = GETDATE()
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId));

                    transaction.Commit();
                    TempData["Success"] = "Đã đặt địa chỉ mặc định.";
                }
                catch
                {
                    transaction.Rollback();
                    TempData["Error"] = "Không thể đổi địa chỉ mặc định.";
                }
            }

            return RedirectToAction("Addresses");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAddress(long addressId)
        {
            long accountId;
            if (!TryGetAccountId(out accountId))
                return RedirectToAction("Index", "Login", new { area = "Store" });

            using (var transaction =
                db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    int wasDefault = db.Database.SqlQuery<int>(
                        @"SELECT CASE WHEN IsDefault = 1 THEN 1 ELSE 0 END
                          FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId)
                    ).FirstOrDefault();

                    int deleted = db.Database.ExecuteSqlCommand(
                        @"DELETE FROM UserAddresses
                          WHERE AddressId = @addressId
                            AND AccountId = @accountId",
                        new SqlParameter("@addressId", addressId),
                        new SqlParameter("@accountId", accountId));

                    if (deleted == 0)
                        throw new InvalidOperationException("Không tìm thấy địa chỉ.");

                    if (wasDefault == 1)
                    {
                        db.Database.ExecuteSqlCommand(
                            @";WITH NextAddress AS
                              (
                                  SELECT TOP (1) AddressId
                                  FROM UserAddresses
                                  WHERE AccountId = @accountId
                                  ORDER BY CreatedAt DESC, AddressId DESC
                              )
                              UPDATE UserAddresses
                              SET IsDefault = 1,
                                  UpdatedAt = GETDATE()
                              WHERE AddressId = (SELECT AddressId FROM NextAddress)",
                            new SqlParameter("@accountId", accountId));
                    }

                    transaction.Commit();
                    TempData["Success"] = "Đã xóa địa chỉ.";
                }
                catch
                {
                    transaction.Rollback();
                    TempData["Error"] = "Không thể xóa địa chỉ.";
                }
            }

            return RedirectToAction("Addresses");
        }

        private void ValidateAddress(AccountAddressViewModel model)
        {
            if (!Regex.IsMatch(
                model.Phone ?? "",
                @"^[0-9+\s().-]{9,15}$"))
            {
                ModelState.AddModelError(
                    "Phone",
                    "Số điện thoại chưa đúng định dạng.");
            }
        }

        private bool TryGetAccountId(out long accountId)
        {
            accountId = 0;

            return Session["AccountId"] != null &&
                   long.TryParse(Session["AccountId"].ToString(), out accountId) &&
                   accountId > 0;
        }

        private string FirstModelError()
        {
            return ModelState.Values
                .SelectMany(x => x.Errors)
                .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage)
                    ? "Thông tin địa chỉ không hợp lệ."
                    : x.ErrorMessage)
                .FirstOrDefault()
                ?? "Vui lòng kiểm tra lại thông tin địa chỉ.";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}