namespace AccessoriesStore.Helpers
{
    // Checks an uploaded photo: the type by its name, the size, and the REAL content (the first bytes of the file).
    public static class ImageFileChecker
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        public const int MaxFilesPerUpload = 6;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        // returns an error message, or null when the file is a real, allowed photo
        public static string? Check(string fileName, long length, Stream content)
        {
            string extension = Path.GetExtension(fileName).ToLower();

            if (!AllowedExtensions.Contains(extension))
            {
                return fileName + ": only .jpg, .jpeg, .png and .webp files are allowed.";
            }

            if (length > MaxBytes)
            {
                return fileName + ": the photo is too big. Maximum size is 5 MB.";
            }

            byte[] header = new byte[12];
            int read = content.ReadAtLeast(header, header.Length, false);

            if (read < header.Length)
            {
                return fileName + ": this file is not a valid photo.";
            }

            bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

            bool isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                      && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;

            bool isWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                       && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

            bool matches = false;

            if (extension == ".jpg" || extension == ".jpeg")
            {
                matches = isJpeg;
            }
            else if (extension == ".png")
            {
                matches = isPng;
            }
            else if (extension == ".webp")
            {
                matches = isWebp;
            }

            if (!matches)
            {
                return fileName + ": this file is not a real photo of that type.";
            }

            return null;
        }
    }
}