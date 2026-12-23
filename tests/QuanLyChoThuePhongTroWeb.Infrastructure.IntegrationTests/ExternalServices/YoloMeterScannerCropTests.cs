using System.Collections.Generic;
using System.Linq;
using QuanLyChoThuePhongTroWeb.Infrastructure.ExternalServices.AiAssistants;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.ExternalServices
{
    /// <summary>
    /// Phần tính toán của cách đọc hai bước: tìm dãy số, tính vùng cắt quanh dãy, đổi tọa độ về ảnh gốc.
    /// </summary>
    public class YoloMeterScannerCropTests
    {
        private static YoloMeterScannerService.BoundingBox Box(int classId, float cx, float cy, float w = 20, float h = 40)
            => new(classId, 0.9f, cx, cy, w, h);

        [Fact]
        public void SelectDigitRow_KeepsDigitsAndDecimalZoneOnRow_DropsBoxesOffRow()
        {
            var digits = new List<YoloMeterScannerService.BoundingBox>
            {
                Box(2, 100, 200), Box(5, 130, 202), Box(9, 160, 198), Box(3, 190, 201),
                Box(4, 150, 320) // chữ số in trên mặt đồng hồ, lệch hàng
            };
            var zones = new List<YoloMeterScannerService.BoundingBox> { Box(12, 190, 200), Box(12, 400, 500) };

            var row = YoloMeterScannerService.SelectDigitRow(digits, zones);

            Assert.Equal(5, row.Count);
            Assert.DoesNotContain(row, b => b.CenterY > 300);
            Assert.Single(row, b => b.ClassId == 12);
        }

        [Fact]
        public void SelectDigitRow_ReturnsEmpty_WhenNoDigits()
        {
            var zones = new List<YoloMeterScannerService.BoundingBox> { Box(12, 190, 200) };

            Assert.Empty(YoloMeterScannerService.SelectDigitRow(new List<YoloMeterScannerService.BoundingBox>(), zones));
        }

        [Fact]
        public void ComputeRowCrop_AddsMarginsProportionalToRowSize()
        {
            // Dãy số: x 1000..1100, y 1000..1040. Lề 1,2 lần rộng (120) và 3,5 lần cao (140) ở mỗi phía.
            var row = new List<YoloMeterScannerService.BoundingBox> { Box(2, 1010, 1020), Box(3, 1090, 1020) };

            var crop = YoloMeterScannerService.ComputeRowCrop(row, imageWidth: 3000, imageHeight: 3000);

            Assert.Equal(new Rectangle(880, 860, 340, 320), crop);
        }

        [Fact]
        public void ComputeRowCrop_IsClampedToImage()
        {
            var row = new List<YoloMeterScannerService.BoundingBox> { Box(2, 10, 20), Box(3, 190, 180) };

            var crop = YoloMeterScannerService.ComputeRowCrop(row, imageWidth: 200, imageHeight: 200);

            Assert.Equal(new Rectangle(0, 0, 200, 200), crop);
        }

        [Fact]
        public void ComputeRowCrop_IsNeverEmpty_WhenRowLiesOutsideImage()
        {
            var row = new List<YoloMeterScannerService.BoundingBox> { Box(2, 900, 900, 2, 2) };

            var crop = YoloMeterScannerService.ComputeRowCrop(row, imageWidth: 200, imageHeight: 100);

            Assert.True(crop.Width >= 1 && crop.Height >= 1);
            Assert.True(crop.X >= 0 && crop.Y >= 0 && crop.Right <= 200 && crop.Bottom <= 100);
        }

        [Fact]
        public void ToSourceCoordinates_ReversesLetterbox()
        {
            // Ảnh 1280x640: thu nhỏ 0,5 thành 640x320, chèn 160 điểm ảnh ở trên và dưới.
            var mapped = YoloMeterScannerService.ToSourceCoordinates(Box(2, 320, 320, 20, 40), sourceWidth: 1280, sourceHeight: 640);

            Assert.Equal(640f, mapped.CenterX, 3);
            Assert.Equal(320f, mapped.CenterY, 3);
            Assert.Equal(40f, mapped.Width, 3);
            Assert.Equal(80f, mapped.Height, 3);
            Assert.Equal(2, mapped.ClassId);
        }

        [Theory]
        [InlineData(3000, 1)]
        [InlineData(1, 3000)]
        public void PreprocessLetterbox_HandlesExtremeAspectRatio(int width, int height)
        {
            using var src = new Image<Rgb24>(width, height, new Rgb24(10, 20, 30));

            var tensor = YoloMeterScannerService.PreprocessLetterbox(src);

            Assert.Equal(new[] { 1, 3, 640, 640 }, tensor.Dimensions.ToArray());
        }
    }
}
