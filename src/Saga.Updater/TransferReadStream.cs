using System.Security.Cryptography;

namespace Saga.Updater;

/// <summary>Counts the received HTTP body and retains only the possible gzip trailer.</summary>
internal sealed class TransferReadStream(Stream inner, Action<long> report, long? expectedSize = null, string? expectedSha256 = null) : Stream
{
    private readonly byte[] _tail = new byte[8];
    private readonly SHA256? _hash = expectedSha256 is null ? null : SHA256.Create();
    public long BytesRead { get; private set; }
    public override bool CanRead => inner.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => BytesRead; set => throw new NotSupportedException(); }

    private void Received(byte[] data, int offset, int count)
    {
        if (count == 0) return;
        report(count);
        if (expectedSize is long maximum && BytesRead > maximum - count)
            throw new InvalidDataException("O objeto baixado ultrapassou o tamanho informado.");
        // Save only the last eight encoded bytes, even when a read spans many kilobytes.
        int start = Math.Max(0, count - _tail.Length);
        for (int i = start; i < count; i++) _tail[(int)((BytesRead + i) % _tail.Length)] = data[offset + i];
        BytesRead += count;
        _hash?.TransformBlock(data, offset, count, data, offset);
    }

    public void ValidateIntegrity()
    {
        if (expectedSize is long size && BytesRead != size)
            throw new InvalidDataException("O tamanho do objeto baixado não corresponde ao índice.");
        if (_hash is not null)
        {
            _hash.TransformFinalBlock(new byte[0], 0, 0);
            if (!PortableFiles.Hex(_hash.Hash!).Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("O SHA-256 do objeto baixado não corresponde ao índice.");
        }
    }

    public byte[] GetTail()
    {
        var result = new byte[_tail.Length];
        for (int i = 0; i < result.Length; i++) result[i] = _tail[(int)((BytesRead + i) % _tail.Length)];
        return result;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        int read = inner.Read(buffer, offset, count);
        Received(buffer, offset, read);
        return read;
    }

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        int read = await inner.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
        Received(buffer, offset, read);
        return read;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _hash?.Dispose(); inner.Dispose(); }
        base.Dispose(disposing);
    }
    public override void Flush() => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

internal static class GzipTrailer
{
    private static readonly uint[] Table = CreateTable();

    private static uint[] CreateTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++) value = (value >> 1) ^ ((value & 1) != 0 ? 0xedb88320u : 0);
            table[i] = value;
        }
        return table;
    }

    public static uint AppendCrc(uint crc, byte[] bytes, int count)
    {
        for (int i = 0; i < count; i++) crc = (crc >> 8) ^ Table[(byte)(crc ^ bytes[i])];
        return crc;
    }

    public static void Validate(TransferReadStream wire, uint crc, long expandedSize)
    {
        if (wire.BytesRead < 18) throw new InvalidDataException("O arquivo gzip está incompleto.");
        var tail = wire.GetTail();
        if (ReadUInt32(tail, 0) != crc || ReadUInt32(tail, 4) != unchecked((uint)expandedSize))
            throw new InvalidDataException("O trailer gzip está incompleto ou inválido.");
    }

    private static uint ReadUInt32(byte[] bytes, int offset) => (uint)(bytes[offset] |
        bytes[offset + 1] << 8 | bytes[offset + 2] << 16 | bytes[offset + 3] << 24);
}
