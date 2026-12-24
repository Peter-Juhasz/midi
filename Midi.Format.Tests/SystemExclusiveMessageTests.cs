using Midi.Format.Extensions.GM;
using Midi.Format.Extensions.MPCM;
using Midi.Format.Extensions.Yamaha;
using Midi.Format.LowLevel;
using System.Buffers;

namespace Midi.Format.Tests;

[TestClass]
public sealed class SystemExclusiveMessageTests
{
	private static void AssertWrites(string expected, Action<MidiWriter> write)
	{
		var buffer = new ArrayBufferWriter<byte>();
		write(new(buffer));
		Assert.AreEqual(expected.Replace(" ", ""), Convert.ToHexString(buffer.WrittenSpan));
	}

	[TestMethod]
	public void GeneralMidi()
	{
		AssertWrites("F0 05 7E 7F 09 01 F7", static w => w.WriteGeneralMidiSystemOn());
		AssertWrites("F0 05 7E 7F 09 02 F7", static w => w.WriteGeneralMidiSystemOff());
		AssertWrites("F0 07 7F 7F 04 03 01 40 F7", static w => w.WriteGeneralMidiMidiMasterTuning(0x7F, masterTuneLsb: 0x01, masterTuneMsb: 0x40));
	}

	[TestMethod]
	public void MobilePhoneControl() =>
		AssertWrites("F0 0A 7F 7F 0C 00 01 02 03 04 05 F7", static w => w.WriteMobilePhoneControlMessage(0x7F, 0x01, 0x02, 0x03, [0x04, 0x05]));

	[TestMethod]
	public void YamahaXG()
	{
		AssertWrites("F0 08 43 10 4C 00 00 7E 00 F7", static w => w.WriteYamahaXGSystemOn(0x00, 0x4C, 0x00, 0x00, 0x7E, 0x00));
		AssertWrites("F0 0A 43 11 27 30 00 00 04 02 00 F7", static w => w.WriteYamahaXGMidiMasterTuning(0x01, 0x27, masterTuneMsb: 0x04, masterTuneLsb: 0x02));
		AssertWrites("F0 09 43 12 4C 01 02 03 04 05 F7", static w => w.WriteYamahaXGParameterChange(0x02, 0x4C, 0x01, 0x02, 0x03, [0x04, 0x05]));
		AssertWrites("F0 07 43 22 4C 01 02 03 F7", static w => w.WriteYamahaXGDumpRequest(0x02, 0x4C, 0x01, 0x02, 0x03));
		AssertWrites("F0 07 43 32 4C 01 02 03 F7", static w => w.WriteYamahaXGParameterRequest(0x02, 0x4C, 0x01, 0x02, 0x03));
	}

	[TestMethod]
	public void YamahaXG_DeviceNumberWithMessageType_IsAccepted() =>
		AssertWrites("F0 08 43 10 4C 00 00 7E 00 F7", static w => w.WriteYamahaXGSystemOn(0x10, 0x4C, 0x00, 0x00, 0x7E, 0x00));
}
