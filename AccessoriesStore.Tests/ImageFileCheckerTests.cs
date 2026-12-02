using System.Text;
using AccessoriesStore.Helpers;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class ImageFileCheckerTests
    {
        private static readonly byte[] JpegBytes = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
        private static readonly byte[] PngBytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        private static readonly byte[] WebpBytes = { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50 };

        private static string? Check(string fileName, byte[] bytes, long? length = null)
        {
            using (var stream = new MemoryStream(bytes))
            {
                return ImageFileChecker.Check(fileName, length ?? bytes.Length, stream);
            }
        }

        [Theory]
        [InlineData("photo.jpg")]
        [InlineData("photo.jpeg")]
        [InlineData("PHOTO.JPG")]
        public void A_Real_Jpeg_Is_Accepted(string fileName)
        {
            Assert.Null(Check(fileName, JpegBytes));
        }

        [Fact]
        public void A_Real_Png_Is_Accepted()
        {
            Assert.Null(Check("photo.png", PngBytes));
        }

        [Fact]
        public void A_Real_Webp_Is_Accepted()
        {
            Assert.Null(Check("photo.webp", WebpBytes));
        }

        [Fact]
        public void Text_Disguised_As_A_Photo_Is_Refused()
        {
            var bytes = Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>");

            var error = Check("evil.jpg", bytes);

            Assert.NotNull(error);
            Assert.Contains("not a real photo", error);
        }

        [Fact]
        public void A_Photo_With_The_Wrong_Extension_Is_Refused()
        {
            var error = Check("photo.png", JpegBytes);

            Assert.NotNull(error);
            Assert.Contains("not a real photo", error);
        }

        [Theory]
        [InlineData("vector.svg")]
        [InlineData("shell.php")]
        [InlineData("program.exe")]
        [InlineData("page.html")]
        [InlineData("photo")]
        public void Other_File_Types_Are_Refused(string fileName)
        {
            var error = Check(fileName, JpegBytes);

            Assert.NotNull(error);
            Assert.Contains("only .jpg, .jpeg, .png and .webp", error);
        }

        [Fact]
        public void A_Php_File_Hidden_Behind_A_Photo_Name_Is_Refused()
        {
            var bytes = Encoding.UTF8.GetBytes("<?php echo 'hello'; ?>");

            var error = Check("shell.php.jpg", bytes);

            Assert.NotNull(error);
        }

        [Fact]
        public void A_Photo_Bigger_Than_5_MB_Is_Refused()
        {
            var error = Check("big.jpg", JpegBytes, ImageFileChecker.MaxBytes + 1);

            Assert.NotNull(error);
            Assert.Contains("too big", error);
        }

        [Fact]
        public void A_Photo_Of_Exactly_5_MB_Is_Accepted()
        {
            var error = Check("limit.jpg", JpegBytes, ImageFileChecker.MaxBytes);

            Assert.Null(error);
        }

        [Fact]
        public void A_Tiny_Or_Empty_File_Is_Refused()
        {
            var error = Check("tiny.jpg", new byte[] { 0xFF, 0xD8, 0xFF });

            Assert.NotNull(error);
            Assert.Contains("not a valid photo", error);
        }
    }
}