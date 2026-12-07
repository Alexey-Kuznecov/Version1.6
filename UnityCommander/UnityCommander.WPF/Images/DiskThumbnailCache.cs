
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityCommander.Abstractions.Thumbnail;
using UnityCommander.Common;

namespace UnityCommander.WPF.Images
{
    public sealed class DiskThumbnailCache : IThumbnailCache
    {
        private static readonly byte[] Magic =
        [
            (byte)'U',
            (byte)'C',
            (byte)'T',
            (byte)'H'
        ];

        private const int Version = 1;

        private readonly string _root;

        public int Priority => 0;

        public DiskThumbnailCache(UnityCommanderPath path)
        {
            if (string.IsNullOrWhiteSpace(path.ThumbnailCache))
            {
                throw new ArgumentException(
                    "Cache root is required.",
                    nameof(path.ThumbnailCache));
            }

            _root = path.ThumbnailCache;

            Directory.CreateDirectory(_root);
        }

        public async Task<ThumbnailResult?> GetAsync(
            string key,
            CancellationToken token)
        {
            string path = string.Empty;

            try
            {
                path = GetFilePath(key);

                if (!File.Exists(path))
                {
                    //Debug.WriteLine($"[ThumbnailCache] MISS: {path}");
                    return null;
                }

                byte[] data = await File.ReadAllBytesAsync(path, token);

                if (data.Length < 16)
                {
                    //Debug.WriteLine($"[ThumbnailCache] INVALID SIZE: {data.Length}");
                    return null;
                }

                if (!data.AsSpan(0, 4).SequenceEqual(Magic))
                {
                    //Debug.WriteLine("[ThumbnailCache] INVALID MAGIC");
                    return null;
                }

                int version = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4, 4));

                if (version != Version)
                {
                    //Debug.WriteLine($"[ThumbnailCache] INVALID VERSION: {version}");
                    return null;
                }

                int width = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(8, 4));
                int height = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(12, 4));

                if (width <= 0 || height <= 0)
                {
                    //Debug.WriteLine($"[ThumbnailCache] INVALID DIMENSIONS: {width}x{height}");
                    return null;
                }

                var png = data[16..];

                if (png.Length == 0)
                {
                    //Debug.WriteLine("[ThumbnailCache] EMPTY PNG");
                    return null;
                }

                //Debug.WriteLine($"[ThumbnailCache] HIT: {width}x{height}, {png.Length} bytes");

                return new ThumbnailResult(
                    png,
                    width,
                    height);
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                if (!string.IsNullOrEmpty(path))
                    TryDelete(path);

                return null;
            }
        }

        public async Task SetAsync(
            string key,
            ThumbnailResult value,
            CancellationToken token)
        {
            string path = GetFilePath(key);

            string directory = Path.GetDirectoryName(path)!;

            Directory.CreateDirectory(directory);

            var png = value.PngData;

            byte[] data = new byte[16 + png.Length];

            Magic.CopyTo(data, 0);

            BinaryPrimitives.WriteInt32LittleEndian(
                data.AsSpan(4, 4),
                Version);

            BinaryPrimitives.WriteInt32LittleEndian(
                data.AsSpan(8, 4),
                value.Width);

            BinaryPrimitives.WriteInt32LittleEndian(
                data.AsSpan(12, 4),
                value.Height);

            png.CopyTo(data.AsSpan(16));

            string tempPath = path + "." +
                              Guid.NewGuid().ToString("N") +
                              ".tmp";

            try
            {
                await File.WriteAllBytesAsync(
                    tempPath,
                    data,
                    token);

                File.Move(
                    tempPath,
                    path,
                    overwrite: true);
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        private string GetFilePath(string key)
        {
            var hash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(key)));

            var shard = hash[..2];

            return Path.Combine(
                _root,
                shard,
                hash + ".ucth");
        }

        private static bool TryDelete(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return false;

                File.Delete(path);

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
