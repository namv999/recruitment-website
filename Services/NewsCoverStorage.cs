using System;
using System.IO;
using System.Web;

namespace recruitment_website.Services
{
    public static class NewsCoverStorage
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const int MaxSizeBytes = 2 * 1024 * 1024;
        private const string VirtualFolder = "~/Content/uploads/news";

        public static string Validate(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;
            string extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, extension) < 0)
                return "Ảnh bìa chỉ chấp nhận .jpg, .jpeg, .png, .webp.";
            if (file.ContentLength > MaxSizeBytes)
                return "Ảnh bìa tối đa 2 MiB.";
            if (!HasValidSignature(file, extension))
                return "Nội dung file không phải ảnh hợp lệ.";
            return null;
        }

        public static string Save(HttpPostedFileBase file, HttpServerUtilityBase server)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            string folder = server.MapPath(VirtualFolder);
            Directory.CreateDirectory(folder);
            string name = Guid.NewGuid().ToString("N") + extension;
            file.SaveAs(Path.Combine(folder, name));
            return VirtualFolder + "/" + name;
        }

        public static void DeleteOwned(string imageUrl, HttpServerUtilityBase server)
        {
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith(VirtualFolder + "/", StringComparison.Ordinal)) return;
            string fileName = imageUrl.Substring(VirtualFolder.Length + 1);
            if (fileName != Path.GetFileName(fileName)) return;
            string physicalPath = server.MapPath(imageUrl);
            if (File.Exists(physicalPath)) File.Delete(physicalPath);
        }

        private static bool HasValidSignature(HttpPostedFileBase file, string extension)
        {
            var header = new byte[12];
            file.InputStream.Position = 0;
            int read = file.InputStream.Read(header, 0, header.Length);
            file.InputStream.Position = 0;
            if (read < header.Length) return false;

            if (extension == ".png")
                return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
            if (extension == ".webp")
                return header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                    && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
            return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }
    }
}
