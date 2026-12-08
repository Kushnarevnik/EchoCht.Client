using System.IO;
using System.Text;

namespace EchoChat.Client.Api
{
    public sealed record AudioMetadata(string? Title, string? Artist)
    {
        public static AudioMetadata Read(string path)
        {
            if (!File.Exists(path) || !string.Equals(Path.GetExtension(path), ".mp3", StringComparison.OrdinalIgnoreCase))
                return new AudioMetadata(null, null);

            try
            {
                using var stream = File.OpenRead(path);
                var header = new byte[10];
                if (stream.Read(header, 0, header.Length) == header.Length &&
                    header[0] == (byte)'I' && header[1] == (byte)'D' && header[2] == (byte)'3')
                {
                    var tagSize = ((header[6] & 0x7f) << 21) | ((header[7] & 0x7f) << 14) |
                                  ((header[8] & 0x7f) << 7) | (header[9] & 0x7f);
                    if (tagSize > 0 && tagSize <= 16 * 1024 * 1024 && tagSize <= stream.Length - 10)
                    {
                        var data = new byte[tagSize];
                        stream.ReadExactly(data);
                        var parsed = ReadFrames(data, header[3]);
                        if (!string.IsNullOrWhiteSpace(parsed.Title) || !string.IsNullOrWhiteSpace(parsed.Artist))
                            return parsed;
                    }
                }

                if (stream.Length >= 128)
                {
                    stream.Seek(-128, SeekOrigin.End);
                    var legacy = new byte[128];
                    stream.ReadExactly(legacy);
                    if (legacy[0] == (byte)'T' && legacy[1] == (byte)'A' && legacy[2] == (byte)'G')
                        return new AudioMetadata(ReadLatin1(legacy, 3, 30), ReadLatin1(legacy, 33, 30));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            return new AudioMetadata(null, null);
        }

        private static AudioMetadata ReadFrames(byte[] data, byte version)
        {
            string? title = null;
            string? artist = null;
            var offset = 0;
            while (offset + 10 <= data.Length)
            {
                var id = Encoding.ASCII.GetString(data, offset, 4);
                if (id.All(c => c == '\0' || c == ' ')) break;
                var size = version >= 4
                    ? ((data[offset + 4] & 0x7f) << 21) | ((data[offset + 5] & 0x7f) << 14) | ((data[offset + 6] & 0x7f) << 7) | (data[offset + 7] & 0x7f)
                    : (data[offset + 4] << 24) | (data[offset + 5] << 16) | (data[offset + 6] << 8) | data[offset + 7];
                offset += 10;
                if (size <= 1 || size > data.Length - offset) break;
                if (id is "TIT2" or "TPE1")
                {
                    var value = DecodeText(data, offset, size);
                    if (id == "TIT2") title = value;
                    else artist = value;
                }
                offset += size;
            }
            return new AudioMetadata(title, artist);
        }

        private static string? DecodeText(byte[] data, int offset, int size)
        {
            var encoding = data[offset] switch
            {
                0 => Encoding.Latin1,
                1 => Encoding.Unicode,
                2 => Encoding.BigEndianUnicode,
                3 => Encoding.UTF8,
                _ => Encoding.Latin1
            };
            var value = encoding.GetString(data, offset + 1, size - 1).Trim('\0', ' ', '\r', '\n', '\uFEFF');
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static string? ReadLatin1(byte[] data, int offset, int length)
        {
            var value = Encoding.Latin1.GetString(data, offset, length).Trim('\0', ' ', '\r', '\n');
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }
}
