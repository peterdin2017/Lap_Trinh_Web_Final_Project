using System;
using System.Collections.Generic;
using System.IO;
using System.Web;
using System.Web.Hosting;

namespace Lap_Trinh_Web_Final_Project.Services
{
    // Kiểm tra JPG/PNG/WEBP bằng chữ ký byte, lưu trực tiếp vào ~/Uploads/products và trả về đường dẫn tương đối "Uploads/products/<tên-file>.<ext>"
    public class ImageService
    {
        private const int TOI_DA_BYTE = 5 * 1024 * 1024;
        private const string THU_MUC_AO = "~/Uploads/products";
        private const string TIEN_TO_TUONG_DOI = "Uploads/products/";

        private static readonly string[] DUOI_HOP_LE =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        // Chuẩn hóa đường dẫn ảnh từ DB (dù có hay không có dấu "/" đầu) sang đường dẫn hiển thị trên trình duyệt
        public static string ResolveUrl(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return null;
            }

            string trimmed = imageUrl.Trim();
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            string relative = trimmed.Replace('\\', '/').TrimStart('~').TrimStart('/');
            if (string.IsNullOrWhiteSpace(relative))
            {
                return null;
            }

            string appPath = HttpRuntime.AppDomainAppVirtualPath;
            if (string.IsNullOrEmpty(appPath) || appPath == "/")
            {
                return "/" + relative;
            }

            return appPath.TrimEnd('/') + "/" + relative;
        }

        // Trả về null nếu ảnh hợp lệ, ngược lại trả về câu báo lỗi.
        public string KiemTra(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength <= 0)
            {
                return null;
            }

            string duoi = Path.GetExtension(file.FileName ?? string.Empty)
                .ToLowerInvariant();

            if (Array.IndexOf(DUOI_HOP_LE, duoi) < 0)
            {
                return "Chỉ nhận ảnh .jpg, .jpeg, .png hoặc .webp.";
            }

            if (file.ContentLength > TOI_DA_BYTE)
            {
                return "Mỗi ảnh tối đa 5 MB.";
            }

            if (file.InputStream == null || !file.InputStream.CanSeek)
            {
                return "Không thể đọc dữ liệu ảnh.";
            }

            if (!DungDinhDang(file.InputStream, duoi))
            {
                return "File không phải ảnh hợp lệ hoặc phần mở rộng không đúng.";
            }

            return null;
        }

        // Lưu ảnh an toàn bằng .NET thuần (tránh lỗi crash native DLL trên IIS Express)
        // Trả về đường dẫn tương đối chuẩn: Uploads/products/25_01122026_a1b2c3d4.png
        public string Luu(HttpPostedFileBase file, long productId)
        {
            if (file == null || file.ContentLength <= 0)
            {
                throw new ArgumentException("File ảnh không hợp lệ.", nameof(file));
            }

            if (productId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(productId),
                    "ProductId phải lớn hơn 0.");
            }

            string loi = KiemTra(file);
            if (loi != null)
            {
                throw new InvalidDataException(loi);
            }

            string duoi = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (duoi == ".jpeg")
            {
                duoi = ".jpg";
            }

            string thuMuc = LayThuMucVatLy();
            Directory.CreateDirectory(thuMuc);

            string ngay = DateTime.Now.ToString("ddMMyyyy");
            string ngauNhien = Guid.NewGuid().ToString("N").Substring(0, 8);
            string tenMoi = productId + "_" + ngay + "_" + ngauNhien + duoi;
            string duongDanDayDu = Path.Combine(thuMuc, tenMoi);

            if (file.InputStream.CanSeek)
            {
                file.InputStream.Position = 0;
            }

            using (var output = new FileStream(
                duongDanDayDu,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None))
            {
                file.InputStream.CopyTo(output);
                output.Flush();
            }

            return TIEN_TO_TUONG_DOI + tenMoi;
        }

        // Xóa các file đã lưu trong Uploads/products/ (tương thích cả đường dẫn có hoặc không có dấu "/" đầu).
        public void Xoa(IEnumerable<string> duongDan)
        {
            if (duongDan == null)
            {
                return;
            }

            string thuMucGoc = Path.GetFullPath(LayThuMucVatLy());

            foreach (string path in duongDan)
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                try
                {
                    string chuanHoa = ChuanHoaDuongDanTuongDoi(path);
                    if (chuanHoa == null)
                    {
                        continue;
                    }

                    string tenFile = chuanHoa.Substring(TIEN_TO_TUONG_DOI.Length);
                    if (string.IsNullOrWhiteSpace(tenFile) || tenFile.Contains("/") || tenFile.Contains(".."))
                    {
                        continue;
                    }

                    string file = Path.GetFullPath(Path.Combine(thuMucGoc, tenFile));
                    if (!file.StartsWith(thuMucGoc, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (File.Exists(file))
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // Không làm hỏng luồng chính nếu file đang bị tiến trình khác giữ tạm thời.
                }
            }
        }

        internal static string ChuanHoaDuongDanTuongDoi(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            string chuanHoa = path.Trim().Replace('\\', '/').TrimStart('~').TrimStart('/');
            if (!chuanHoa.StartsWith(TIEN_TO_TUONG_DOI, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return chuanHoa;
        }

        private static string LayThuMucVatLy()
        {
            string mapped = HostingEnvironment.MapPath(THU_MUC_AO);
            if (!string.IsNullOrWhiteSpace(mapped))
            {
                return mapped;
            }

            if (HttpContext.Current != null)
            {
                return HttpContext.Current.Server.MapPath(THU_MUC_AO);
            }

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "products");
        }

        private static bool DungDinhDang(Stream stream, string duoi)
        {
            long viTriBanDau = stream.Position;

            try
            {
                stream.Position = 0;
                byte[] header = new byte[12];
                int soByte = stream.Read(header, 0, header.Length);

                if (soByte < 4)
                {
                    return false;
                }

                if (duoi == ".jpg" || duoi == ".jpeg")
                {
                    return header[0] == 0xFF
                        && header[1] == 0xD8
                        && header[2] == 0xFF;
                }

                if (duoi == ".png")
                {
                    return soByte >= 8
                        && header[0] == 0x89
                        && header[1] == 0x50
                        && header[2] == 0x4E
                        && header[3] == 0x47
                        && header[4] == 0x0D
                        && header[5] == 0x0A
                        && header[6] == 0x1A
                        && header[7] == 0x0A;
                }

                if (duoi == ".webp")
                {
                    return soByte >= 12
                        && header[0] == 'R'
                        && header[1] == 'I'
                        && header[2] == 'F'
                        && header[3] == 'F'
                        && header[8] == 'W'
                        && header[9] == 'E'
                        && header[10] == 'B'
                        && header[11] == 'P';
                }

                return false;
            }
            finally
            {
                stream.Position = viTriBanDau;
            }
        }
    }
}
