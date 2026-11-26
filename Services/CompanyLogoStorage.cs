using System;
using System.IO;
using System.Web;

namespace recruitment_website.Services
{
    public static class CompanyLogoStorage
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const int MaxSizeBytes = 2 * 1024 * 1024;
        private const string VirtualFolder = "~/Content/uploads/logos";

        public static string Validate(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;

            string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, ext) < 0)
                return "Logo chỉ chấp nhận .jpg, .jpeg, .png, .webp.";
            if (file.ContentLength > MaxSizeBytes)
                return "Logo tối đa 2 MB.";
            if (!HasValidSignature(file, ext))
                return "Nội dung file không phải ảnh hợp lệ.";
            return null;
        }

        public static string Save(HttpPostedFileBase file, HttpServerUtilityBase server)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            string folder = server.MapPath(VirtualFolder);
            Directory.CreateDirectory(folder);

            string name = Guid.NewGuid().ToString("N") + ext;
            file.SaveAs(Path.Combine(folder, name));
            return VirtualFolder + "/" + name;
        }

        public static void DeleteOwned(string logoUrl, HttpServerUtilityBase server)
        {
            if (string.IsNullOrEmpty(logoUrl)) return;
            if (!logoUrl.StartsWith(VirtualFolder + "/", StringComparison.Ordinal)) return;

            string fileName = logoUrl.Substring(VirtualFolder.Length + 1);
            if (fileName != Path.GetFileName(fileName)) return;

            string physical = server.MapPath(logoUrl);
            if (File.Exists(physical)) File.Delete(physical);
        }

        private static bool HasValidSignature(HttpPostedFileBase file, string ext)
        {
            var head = new byte[12];
            file.InputStream.Position = 0;
            int read = file.InputStream.Read(head, 0, head.Length);
            file.InputStream.Position = 0;
            if (read < head.Length) return false;

            if (ext == ".png")
                return head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47;
            if (ext == ".webp")
                return head[0] == 0x52 && head[1] == 0x49 && head[2] == 0x46 && head[3] == 0x46
                    && head[8] == 0x57 && head[9] == 0x45 && head[10] == 0x42 && head[11] == 0x50;
            return head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF;
        }
    }
}
