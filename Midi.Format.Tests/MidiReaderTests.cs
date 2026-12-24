using Midi.Format.LowLevel;

namespace Midi.Format.Tests;

[TestClass]
public sealed class MidiReaderTests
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
	public void ReadVariableLength(byte[] bytes, int value)
	{
		var memory = new ReadOnlyMemory<byte>(bytes);
		var actual = MidiReader.ReadVariableLengthQuantity(ref memory);
		Assert.AreEqual(value, actual);
		Assert.AreEqual(0, memory.Length);
	}

	[TestMethod]
	public void Division_TicksPerQuarterNote()
	{
		var header = new MidiHeader(MidiFormat.SingleTrack, 1, 0x0060);
		Assert.IsTrue(header.TryGetTicksPerQuarterNote(out var tpqn));
		Assert.AreEqual(96, tpqn);
		Assert.IsFalse(header.TryGetSmpteTiming(out var fps, out var tpf));
	}

	[TestMethod]
	[DataRow(0xE804, 24, 4)]
	[DataRow(0xE728, 25, 40)]
	[DataRow(0xE350, 29, 80)]
	[DataRow(0xE250, 30, 80)]
	public void Division_SmpteTiming(int division, int expectedFramesPerSecond, int expectedTicksPerFrame)
	{
		var header = new MidiHeader(Format: MidiFormat.SingleTrack, NumberOfTracks: 1, Division: (ushort)division);
		Assert.IsTrue(header.TryGetSmpteTiming(out var framesPerSecond, out var ticksPerFrame));
		Assert.AreEqual(expectedFramesPerSecond, framesPerSecond);
		Assert.AreEqual(expectedTicksPerFrame, ticksPerFrame);
		Assert.IsFalse(header.TryGetTicksPerQuarterNote(out _));
	}
}

