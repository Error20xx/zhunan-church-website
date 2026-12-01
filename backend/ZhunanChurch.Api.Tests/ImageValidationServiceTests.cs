using Microsoft.AspNetCore.Http;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Tests;

public sealed class ImageValidationServiceTests
{
    private readonly ImageValidationService service = new();

    [Fact]
    public async Task ValidPngReadsDimensions() => Assert.Equal(("png", 32, 24), await Validate(Png(32, 24), "image/png", "photo.png"));

    [Fact]
    public async Task ValidJpegReadsDimensions() => Assert.Equal(("jpg", 40, 30), await Validate(Jpeg(40, 30), "image/jpeg", "photo.jpg"));

    [Theory]
    [InlineData("VP8 ")]
    [InlineData("VP8L")]
    [InlineData("VP8X")]
    public async Task ValidWebpVariantsReadDimensions(string variant)
    {
        var result = await Validate(Webp(variant, 48, 36), "image/webp", "photo.webp");
        Assert.Equal(("webp", 48, 36), result);
    }

    [Fact]
    public async Task RejectsOversizedImage() => await Assert.ThrowsAsync<InvalidDataException>(() => Validate(new byte[5 * 1024 * 1024 + 1], "image/png", "photo.png"));

    [Theory]
    [InlineData("image/x-msdownload", "photo.png")]
    [InlineData("image/png", "photo.exe")]
    public async Task SignatureWinsOverMimeAndExtension(string contentType, string name) => await Assert.ThrowsAsync<InvalidDataException>(() => Validate(Jpeg(10, 10), contentType, name));

    [Fact]
    public async Task RejectsInvalidSignature() => await Assert.ThrowsAsync<InvalidDataException>(() => Validate(new byte[] { 1, 2, 3 }, "image/png", "photo.png"));

    [Fact]
    public async Task RejectsDimensionsOverLimit() => await Assert.ThrowsAsync<InvalidDataException>(() => Validate(Png(4097, 10), "image/png", "photo.png"));

    private async Task<(string Extension, int Width, int Height)> Validate(byte[] bytes, string contentType, string name)
    {
        var form = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name) { Headers = new HeaderDictionary() };
        form.Headers["Content-Type"] = contentType;
        var result = await service.ValidateAsync(form, CancellationToken.None);
        return (result.Extension, result.Width, result.Height);
    }

    private static byte[] Png(int width, int height)
    {
        var bytes = new byte[32];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        WriteBigEndian(bytes, 16, width); WriteBigEndian(bytes, 20, height); return bytes;
    }
    private static byte[] Jpeg(int width, int height) => new byte[] { 0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x07, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 0xFF, 0xD9 };
    private static byte[] Webp(string variant, int width, int height)
    {
        var bytes = new byte[64]; "RIFF"u8.CopyTo(bytes); "WEBP"u8.CopyTo(bytes.AsSpan(8)); System.Text.Encoding.ASCII.GetBytes(variant).CopyTo(bytes, 12);
        if (variant == "VP8X") { bytes[24] = (byte)(width - 1); bytes[25] = (byte)((width - 1) >> 8); bytes[27] = (byte)(height - 1); bytes[28] = (byte)((height - 1) >> 8); }
        else if (variant == "VP8L") { bytes[20] = 0x2F; bytes[21] = (byte)((width - 1) & 0xFF); bytes[22] = (byte)(((width - 1) >> 8) & 0x3F | (((height - 1) & 0x03) << 6)); bytes[23] = (byte)((height - 1) >> 2); bytes[24] = (byte)((height - 1) >> 10); }
        else { bytes[26] = (byte)width; bytes[27] = (byte)(width >> 8); bytes[28] = (byte)height; bytes[29] = (byte)(height >> 8); }
        return bytes;
    }
    private static void WriteBigEndian(byte[] bytes, int offset, int value) { bytes[offset] = (byte)(value >> 24); bytes[offset + 1] = (byte)(value >> 16); bytes[offset + 2] = (byte)(value >> 8); bytes[offset + 3] = (byte)value; }
}
