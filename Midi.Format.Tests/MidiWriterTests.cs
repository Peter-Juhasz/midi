using Midi.Format.LowLevel;

namespace Midi.Format.Tests;

[TestClass]
public sealed class MidiWriterTests
{
	[TestMethod]
	[DataRow(new byte[] { 0x00 }, 0x00)]
	[DataRow(new byte[] { 0x40 }, 0x40)]
	[DataRow(new byte[] { 0x7F }, 0x7F)]
	[DataRow(new byte[] { 0x81, 0x00 }, 0x80)]
	[DataRow(new byte[] { 0xC0, 0x00 }, 0x2000)]
	[DataRow(new byte[] { 0xFF, 0x7F }, 0x3FFF)]
	[DataRow(new byte[] { 0x81, 0x80, 0x00 }, 0x4000)]
	[DataRow(new byte[] { 0xC0, 0x80, 0x00 }, 0x100000)]
	[DataRow(new byte[] { 0xFF, 0xFF, 0x7F }, 0x1FFFFF)]
	[DataRow(new byte[] { 0x81, 0x80, 0x80, 0x00 }, 0x200000)]
	[DataRow(new byte[] { 0xC0, 0x80, 0x80, 0x00 }, 0x8000000)]
	[DataRow(new byte[] { 0xFF, 0xFF, 0xFF, 0x7F }, 0x0FFFFFFF)]
	public void WriteVariableLength(byte[] bytes, int value)
	{
		Span<byte> buffer = stackalloc byte[4];
		var writtenCount = MidiWriter.WriteVariableLengthQuantity(buffer, value);
		Assert.HasCount(writtenCount, bytes);
		Assert.IsTrue(buffer[..writtenCount].SequenceEqual(bytes));
	}
}

