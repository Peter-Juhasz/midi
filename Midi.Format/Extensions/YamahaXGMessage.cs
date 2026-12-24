using Midi.Format.LowLevel;

namespace Midi.Format.Extensions.Yamaha;

// https://drive.google.com/file/d/19ae3pfH5-alttTamM8utnLTnOx3-TrgY/view

public static partial class WellKnownManufacturers
{
	public const byte Yamaha = 0x43;
}

public static partial class MobilePhoneControlMessageExtensions
{
	private const byte ParameterChange = 0x10;
	private const byte DumpRequest = 0x20;
	private const byte ParameterRequest = 0x30;

	// the high nibble selects the message type, the low nibble is the device number
	private static byte GetDeviceByte(byte messageType, byte deviceNumber) => (byte)(messageType | (deviceNumber & 0x0F));

	extension(MidiWriter writer)
	{
		public void WriteYamahaXGSystemOn(byte deviceNumber, byte modelId, byte addressHigh, byte addressMid, byte addressLow, byte data)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Yamaha,
			[
				GetDeviceByte(ParameterChange, deviceNumber),
				modelId,
				addressHigh,
				addressMid,
				addressLow,
				data,
			]);
		}

		public void WriteYamahaXGMidiMasterTuning(byte deviceNumber, byte modelId, byte masterTuneMsb, byte masterTuneLsb)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Yamaha,
			[
				GetDeviceByte(ParameterChange, deviceNumber),
				modelId,
				0x30,
				0x00,
				0x00,
				masterTuneMsb,
				masterTuneLsb,
				0x00,
			]);
		}

		public void WriteYamahaXGParameterRequest(byte deviceNumber, byte modelId, byte addressHigh, byte addressMid, byte addressLow)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Yamaha,
			[
				GetDeviceByte(ParameterRequest, deviceNumber),
				modelId,
				addressHigh,
				addressMid,
				addressLow,
			]);
		}

		public void WriteYamahaXGDumpRequest(byte deviceNumber, byte modelId, byte addressHigh, byte addressMid, byte addressLow)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Yamaha,
			[
				GetDeviceByte(DumpRequest, deviceNumber),
				modelId,
				addressHigh,
				addressMid,
				addressLow,
			]);
		}

		public void WriteYamahaXGParameterChange(byte deviceNumber, byte modelId, byte addressHigh, byte addressMid, byte addressLow, ReadOnlySpan<byte> data)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Yamaha,
			[
				GetDeviceByte(ParameterChange, deviceNumber),
				modelId,
				addressHigh,
				addressMid,
				addressLow,
				..data
			]);
		}
	}
}
