using Midi.Format.LowLevel;
using Midi.Format.Model;
using System.Buffers;

namespace Midi.Format.Tests;

[TestClass]
public sealed class MidiEventDataTests
{
	[TestMethod]
	[DataRow(0x80, 2)]
	[DataRow(0x9F, 2)]
	[DataRow(0xA0, 2)]
	[DataRow(0xBF, 2)]
	[DataRow(0xC0, 1)]
	[DataRow(0xDF, 1)]
	[DataRow(0xE0, 2)]
	[DataRow(0xEF, 2)]
	[DataRow(0xF0, -1)]
	[DataRow(0xF1, 1)]
	[DataRow(0xF2, 2)]
	[DataRow(0xF3, 1)]
	[DataRow(0xF6, 0)]
	[DataRow(0xF7, 0)]
	[DataRow(0xF8, 0)]
	[DataRow(0xFF, 0)]
	public void GetParameterCount(int status, int expected) =>
		Assert.AreEqual(expected, MidiEventData.GetParameterCount((byte)status));

	[TestMethod]
	public void GetParameterCount_DataByte_Throws() =>
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(static () => MidiEventData.GetParameterCount(0x7F));

	[TestMethod]
	[DataRow("F700", DisplayName = "empty")]
	[DataRow("F702F87F", DisplayName = "escaped data")]
	[DataRow("F70343F7F7", DisplayName = "system exclusive continuation")]
	public void EscapeEvent_RoundTripsThroughModel(string hex)
	{
		ReadOnlyMemory<byte> data = Convert.FromHexString(hex);
		byte? runningStatus = null;
		var model = MidiReader.ReadMidiEvent(ref data, ref runningStatus).ToModel();
		Assert.IsInstanceOfType<MidiSystemExclusiveEvent>(model);

		var buffer = new ArrayBufferWriter<byte>();
		new MidiWriter(buffer).WriteEvent(model);
		Assert.AreEqual(hex, Convert.ToHexString(buffer.WrittenSpan));
	}

	[TestMethod]
	[DataRow("F100")]
	[DataRow("F20000")]
	[DataRow("F300")]
	[DataRow("F6")]
	[DataRow("F8")]
	[DataRow("FE")]
	public void ReadMidiEvent_UnescapedSystemMessage_Throws(string hex)
	{
		ReadOnlyMemory<byte> data = Convert.FromHexString(hex);
		byte? runningStatus = null;
		Assert.ThrowsExactly<InvalidDataException>(() => MidiReader.ReadMidiEvent(ref data, ref runningStatus));
	}
}
