namespace ZhunanChurch.Api.Services;

public sealed class ImageValidationService : IImageValidationService
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private const int MaxDimension = 4096;
    public async Task<ValidatedImage> ValidateAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaxBytes) throw new InvalidDataException("Unsupported or invalid image format.");
        await using var stream = file.OpenReadStream();
        var header = new byte[32];
        var read = await ReadAtMostAsync(stream, header, cancellationToken);
        ValidatedImage result;
        if (read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            result = CreateValidated("png", "image/png", ReadBigEndian(header, 16), ReadBigEndian(header, 20));
        else if (read >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            if (stream.CanSeek) stream.Position = 0;
            result = await ParseWebpAsync(stream, header.AsMemory(0, read), cancellationToken);
        }
        else if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            if (stream.CanSeek) stream.Position = 0;
            result = await ParseJpegAsync(stream, cancellationToken);
        }
        else throw new InvalidDataException("Unsupported or invalid image format.");

        var declaredType = file.ContentType?.Trim().ToLowerInvariant();
        var declaredExtension = Path.GetExtension(file.FileName)?.TrimStart('.').ToLowerInvariant();
        var extensionMatches = result.Extension == "jpg" ? declaredExtension is "jpg" or "jpeg" : declaredExtension == result.Extension;
        if (declaredType != result.ContentType || !extensionMatches)
            throw new InvalidDataException("Image MIME type or extension does not match its content.");
        return result;
    }

    private static ValidatedImage CreateValidated(string extension, string contentType, int width, int height)
    {
        if (width <= 0 || height <= 0 || width > MaxDimension || height > MaxDimension)
            throw new InvalidDataException("Image dimensions exceed the allowed limit.");
        return new ValidatedImage(extension, contentType, width, height);
    }

    private static async Task<ValidatedImage> ParseWebpAsync(Stream stream, ReadOnlyMemory<byte> header, CancellationToken cancellationToken)
    {
        if (header.Length < 16) throw new InvalidDataException("Unsupported or invalid image format.");
        var riff = new byte[12];
        if (await ReadAtMostAsync(stream, riff, cancellationToken) < riff.Length) throw new InvalidDataException("Unsupported or invalid image format.");
        var chunk = new byte[8];
        var read = await ReadAtMostAsync(stream, chunk, cancellationToken);
        if (read < 8) throw new InvalidDataException("Unsupported or invalid image format.");
        var kind = System.Text.Encoding.ASCII.GetString(chunk, 0, 4);
        if (kind == "VP8X")
        {
            var data = new byte[10];
            if (await ReadAtMostAsync(stream, data, cancellationToken) < data.Length) throw new InvalidDataException("Unsupported or invalid image format.");
            var width = 1 + data[4] + (data[5] << 8) + (data[6] << 16);
            var height = 1 + data[7] + (data[8] << 8) + (data[9] << 16);
            return CreateValidated("webp", "image/webp", width, height);
        }
        if (kind == "VP8L")
        {
            var data = new byte[5];
            if (await ReadAtMostAsync(stream, data, cancellationToken) < data.Length || data[0] != 0x2F) throw new InvalidDataException("Unsupported or invalid image format.");
            var width = 1 + (data[1] | ((data[2] & 0x3F) << 8));
            var height = 1 + (((data[2] >> 6 & 0x03) | (data[3] << 2) | ((data[4] & 0x0F) << 10)));
            return CreateValidated("webp", "image/webp", width, height);
        }
        if (kind == "VP8 ")
        {
            var data = new byte[10];
            if (await ReadAtMostAsync(stream, data, cancellationToken) < data.Length) throw new InvalidDataException("Unsupported or invalid image format.");
            var width = data[6] | (data[7] << 8);
            var height = data[8] | (data[9] << 8);
            return CreateValidated("webp", "image/webp", width & 0x3FFF, height & 0x3FFF);
        }
        throw new InvalidDataException("Unsupported or invalid image format.");
    }

    private static async Task<ValidatedImage> ParseJpegAsync(Stream stream, CancellationToken cancellationToken)
    {
        while (true)
        {
            var markerPrefix = await ReadByteAsync(stream, cancellationToken);
            if (markerPrefix < 0) throw new InvalidDataException("Unsupported or invalid image format.");
            if (markerPrefix != 0xFF) continue;
            var marker = await ReadByteAsync(stream, cancellationToken);
            while (marker == 0xFF) marker = await ReadByteAsync(stream, cancellationToken);
            if (marker < 0 || marker == 0xD9 || marker == 0xDA) throw new InvalidDataException("Unsupported or invalid image format.");
            if (marker is >= 0xD0 and <= 0xD8 or 0x01) continue;
            var lengthBytes = new byte[2];
            if (await ReadAtMostAsync(stream, lengthBytes, cancellationToken) < 2) throw new InvalidDataException("Unsupported or invalid image format.");
            var length = (lengthBytes[0] << 8) | lengthBytes[1];
            if (length < 2) throw new InvalidDataException("Unsupported or invalid image format.");
            if (marker is >= 0xC0 and <= 0xC3 or >= 0xC5 and <= 0xC7 or >= 0xC9 and <= 0xCB or >= 0xCD and <= 0xCF)
            {
                var data = new byte[5];
                if (await ReadAtMostAsync(stream, data, cancellationToken) < 5) throw new InvalidDataException("Unsupported or invalid image format.");
                var height = (data[1] << 8) | data[2];
                var width = (data[3] << 8) | data[4];
                return CreateValidated("jpg", "image/jpeg", width, height);
            }
            var skip = length - 2;
            await DrainAsync(stream, skip, cancellationToken);
        }
    }

    private static async Task<int> ReadAtMostAsync(Stream stream, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[total..], cancellationToken);
            if (read == 0) break;
            total += read;
        }
        return total;
    }
    private static async Task<int> ReadByteAsync(Stream stream, CancellationToken cancellationToken)
    {
        var b = new byte[1];
        return await ReadAtMostAsync(stream, b, cancellationToken) == 1 ? b[0] : -1;
    }
    private static async Task DrainAsync(Stream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[Math.Min(4096, count)];
        while (count > 0)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, count)), cancellationToken);
            if (read == 0) throw new InvalidDataException("Unsupported or invalid image format.");
            count -= read;
        }
    }
    private static int ReadBigEndian(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
}
