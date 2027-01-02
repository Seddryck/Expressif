namespace Expressif.Readers;

internal sealed class BorrowedStream(Stream inner) : Stream
{
    private ReadOnlyMemory<byte> prefix;

    // Probe only a bounded prefix. Replay it on pipes without seeking or buffering the entire source.
    internal string DetectLineTerminator()
    {
        var buffer = new byte[4096];
        var length = 0;
        while (length < buffer.Length)
        {
            var count = inner.Read(buffer, length, buffer.Length - length);
            if (count == 0)
                break;
            length += count;
            if (buffer.AsSpan(0, length).Contains((byte)'\n'))
                break;
        }
        prefix = buffer.AsMemory(0, length);
        var lf = prefix.Span.IndexOf((byte)'\n');
        return lf < 0 ? Environment.NewLine : lf > 0 && buffer[lf - 1] == '\r' ? "\r\n" : "\n";
    }

    public override bool CanRead => inner.CanRead;
    public override bool CanSeek => prefix.IsEmpty && inner.CanSeek;
    public override bool CanWrite => inner.CanWrite;
    public override long Length => inner.Length;
    public override long Position { get => inner.Position; set => inner.Position = value; }
    public override void Flush() => inner.Flush();
    public override int Read(byte[] buffer, int offset, int count)
    {
        // PocketCsvReader interprets a short buffer as EOF. A pipe may deliver
        // a partial block even though the writer has more records to send.
        var destination = buffer.AsSpan(offset, count);
        var copied = Math.Min(prefix.Length, count);
        prefix.Span[..copied].CopyTo(destination);
        prefix = prefix[copied..];
        var remaining = destination[copied..];
        return copied + inner.ReadAtLeast(remaining, remaining.Length, throwOnEndOfStream: false);
    }

    public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
    public override void SetLength(long value) => inner.SetLength(value);
    public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
}
