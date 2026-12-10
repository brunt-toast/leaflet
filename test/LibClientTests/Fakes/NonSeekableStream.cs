namespace LibClientTests.Fakes;

internal sealed class NonSeekableStream : MemoryStream
{
    public override bool CanSeek => false;
}
