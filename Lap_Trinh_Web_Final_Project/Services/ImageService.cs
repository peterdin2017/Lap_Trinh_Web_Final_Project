using System;
using System.Collections.Generic;
using System.IO;
using System.Web;
using ImageMagick;

namespace Lap_Trinh_Web_Final_Project.Services
{
    // Nhận JPG/PNG/WEBP, chuyển sang WEBP và lưu tại ~/Uploads/products
    public class ImageService
    {
        private const int TOI_DA_BYTE = 5 * 1024 * 1024;
        private const string THU_MUC = "~/Uploads/products";

        private static readonly string[] DUOI_HOP_LE =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        // Trả về null nếu ảnh hợp lệ, ngược lại trả về câu báo lỗi.
        public string KiemTra(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0)
            {
                return null;
            }

            string duoi = Path.GetExtension(file.FileName ?? "")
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

        // Chuyển ảnh sang WEBP rồi lưu với tên có ProductId và ngày tạo.
        // Ví dụ: 25_30112026_a1b2c3d4.webp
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

            string thuMuc = HttpContext.Current.Server.MapPath(THU_MUC);
            Directory.CreateDirectory(thuMuc);

            string ngay = DateTime.Now.ToString("ddMMyyyy");
            string ngauNhien = Guid.NewGuid().ToString("N").Substring(0, 8);
            string tenMoi = productId + "_" + ngay + "_" + ngauNhien + ".webp";
            string duongDanDayDu = Path.Combine(thuMuc, tenMoi);

            file.InputStream.Position = 0;

            using (var image = new MagickImage(file.InputStream))
            {
                image.Format = MagickFormat.WebP;
                image.Quality = 82;
                image.Strip();
                image.Write(duongDanDayDu);
            }

            return "/Uploads/products/" + tenMoi;
        }

        // Xóa các file đã lưu, thường dùng khi thao tác database thất bại.
        public void Xoa(IEnumerable<string> duongDan)
        {
            if (duongDan == null)
            {
                return;
            }

            foreach (string path in duongDan)
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                try
                {
                    string file = HttpContext.Current.Server.MapPath("~" + path);

                    if (File.Exists(file))
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // Không làm hỏng luồng chính nếu không xóa được file.
                }
            }
        }

        private static bool DungDinhDang(Stream stream, string duoi)
        {
            long viTriBanDau = stream.Position;

            try
            {
                byte[] header = new byte[12];
                int soByte = stream.Read(header, 0, header.Length);

                if (soByte < header.Length)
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
                    return header[0] == 0x89
                        && header[1] == 0x50
                        && header[2] == 0x4E
                        && header[3] == 0x47;
                }

                if (duoi == ".webp")
                {
                    return header[0] == 'R'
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