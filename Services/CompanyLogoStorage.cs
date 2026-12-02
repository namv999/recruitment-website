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
        private const string AvatarVirtualFolder = "~/Content/uploads/avatars";
        private const string JobCoverVirtualFolder = "~/Content/uploads/jobs";
        private const string JobGalleryVirtualFolder = "~/Content/uploads/jobs/gallery";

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

        public static string ValidateJobCover(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;
            string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, ext) < 0)
                return "Ảnh bìa chỉ chấp nhận .jpg, .jpeg, .png, .webp.";
            if (file.ContentLength > MaxSizeBytes)
                return "Ảnh bìa tối đa 2 MiB.";
            if (!HasValidSignature(file, ext))
                return "Nội dung file không phải ảnh hợp lệ.";
            return null;
        }

        public static string SaveJobCover(HttpPostedFileBase file, HttpServerUtilityBase server)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            string folder = server.MapPath(JobCoverVirtualFolder);
            Directory.CreateDirectory(folder);
            string name = Guid.NewGuid().ToString("N") + ext;
            file.SaveAs(Path.Combine(folder, name));
            return JobCoverVirtualFolder + "/" + name;
        }

        public static string ValidateJobGalleryImage(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;
            string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, ext) < 0)
                return "Ảnh thư viện chỉ chấp nhận .jpg, .jpeg, .png, .webp.";
            if (file.ContentLength > MaxSizeBytes)
                return "Mỗi ảnh thư viện tối đa 2 MiB.";
            if (!HasValidSignature(file, ext))
                return "Nội dung file không phải ảnh hợp lệ.";
            return null;
        }

        public static string SaveJobGalleryImage(HttpPostedFileBase file, HttpServerUtilityBase server)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            string folder = server.MapPath(JobGalleryVirtualFolder);
            Directory.CreateDirectory(folder);
            string name = Guid.NewGuid().ToString("N") + ext;
            file.SaveAs(Path.Combine(folder, name));
            return JobGalleryVirtualFolder + "/" + name;
        }

        public static void DeleteOwnedJobGalleryImage(string imageUrl, HttpServerUtilityBase server)
        {
            DeleteOwnedFile(imageUrl, JobGalleryVirtualFolder, server);
        }

        public static void DeleteOwnedJobCover(string coverUrl, HttpServerUtilityBase server)
        {
            DeleteOwnedFile(coverUrl, JobCoverVirtualFolder, server);
        }

        public static void DeleteOwned(string logoUrl, HttpServerUtilityBase server)
        {
            DeleteOwnedFile(logoUrl, VirtualFolder, server);
        }

        public static string ValidateAvatar(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;

            string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, ext) < 0)
                return "Ảnh đại diện chỉ chấp nhận .jpg, .jpeg, .png, .webp.";
            if (file.ContentLength > MaxSizeBytes)
                return "Ảnh đại diện tối đa 2 MB.";
            if (!HasValidSignature(file, ext))
                return "Nội dung file không phải ảnh hợp lệ.";
            return null;
        }

        public static string SaveAvatar(HttpPostedFileBase file, HttpServerUtilityBase server)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            string folder = server.MapPath(AvatarVirtualFolder);
            Directory.CreateDirectory(folder);
            string name = Guid.NewGuid().ToString("N") + ext;
            file.SaveAs(Path.Combine(folder, name));
            return AvatarVirtualFolder + "/" + name;
        }

        public static void DeleteOwnedAvatar(string avatarUrl, HttpServerUtilityBase server)
        {
            DeleteOwnedFile(avatarUrl, AvatarVirtualFolder, server);
        }

        private static void DeleteOwnedFile(string fileUrl, string virtualFolder, HttpServerUtilityBase server)
        {
            if (string.IsNullOrEmpty(fileUrl) || !fileUrl.StartsWith(virtualFolder + "/", StringComparison.Ordinal)) return;
            string fileName = fileUrl.Substring(virtualFolder.Length + 1);
            if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName)) return;

            string root = Path.GetFullPath(server.MapPath(virtualFolder) + Path.DirectorySeparatorChar);
            string physical = Path.GetFullPath(server.MapPath(fileUrl));
            if (!physical.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return;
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
