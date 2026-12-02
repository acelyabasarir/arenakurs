using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ArenaKurs.Web.Services
{
    public static class FileUploadSecurityHelper
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] AllowedDocumentExtensions = { ".pdf", ".doc", ".docx" };

        public static async Task<(bool IsValid, string ErrorMessage, string Extension)> ValidateImageAsync(IFormFile? file, long maxBytes = 10 * 1024 * 1024)
        {
            if (file == null || file.Length == 0)
                return (false, "Lütfen bir görsel dosyası seçiniz.", string.Empty);

            if (file.Length > maxBytes)
                return (false, $"Görsel dosya boyutu en fazla {maxBytes / (1024 * 1024)} MB olabilir.", string.Empty);

            var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? string.Empty;
            if (!AllowedImageExtensions.Contains(ext))
                return (false, "Yalnızca JPG, JPEG, PNG veya WEBP formatında görseller yüklenebilir.", string.Empty);

            var header = new byte[12];
            using (var stream = file.OpenReadStream())
            {
                var bytesRead = await stream.ReadAsync(header, 0, header.Length);
                if (bytesRead < 4)
                    return (false, "Geçersiz veya bozuk görsel dosyası.", string.Empty);
            }

            bool signatureOk = ext switch
            {
                ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
                ".webp" => header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                           header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
                _ => false
            };

            if (!signatureOk)
                return (false, "Dosya içeriği seçilen görsel formatıyla eşleşmiyor.", string.Empty);

            return (true, string.Empty, ext);
        }

        public static async Task<(bool IsValid, string ErrorMessage, string Extension)> ValidateResumeAsync(IFormFile? file, long maxBytes = 10 * 1024 * 1024)
        {
            if (file == null || file.Length == 0)
                return (false, "Lütfen özgeçmiş (CV) dosyanızı yükleyiniz.", string.Empty);

            if (file.Length > maxBytes)
                return (false, $"Özgeçmiş dosyası boyutu maksimum {maxBytes / (1024 * 1024)} MB olabilir.", string.Empty);

            var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? string.Empty;
            if (!AllowedDocumentExtensions.Contains(ext))
                return (false, "Özgeçmiş dosyası yalnızca PDF veya Word (.doc, .docx) formatında olmalıdır.", string.Empty);

            var header = new byte[8];
            using (var stream = file.OpenReadStream())
            {
                var bytesRead = await stream.ReadAsync(header, 0, header.Length);
                if (bytesRead < 4)
                    return (false, "Geçersiz veya bozuk özgeçmiş dosyası.", string.Empty);
            }

            bool signatureOk = ext switch
            {
                // %PDF
                ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
                // OLE2 Compound Document (.doc)
                ".doc" => header[0] == 0xD0 && header[1] == 0xCF && header[2] == 0x11 && header[3] == 0xE0,
                // ZIP container (.docx)
                ".docx" => header[0] == 0x50 && header[1] == 0x4B && (header[2] == 0x03 || header[2] == 0x05 || header[2] == 0x07),
                _ => false
            };

            if (!signatureOk)
                return (false, "Yüklenen dosya içeriği geçerli bir PDF veya Word belgesi değil.", string.Empty);

            return (true, string.Empty, ext);
        }
    }
}
