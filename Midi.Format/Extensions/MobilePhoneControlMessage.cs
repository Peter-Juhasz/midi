using Midi.Format.LowLevel;

namespace Midi.Format.Extensions.MPCM;

// https://drive.google.com/file/d/19ae3pfH5-alttTamM8utnLTnOx3-TrgY/view

public static partial class MobilePhoneControlMessageExtensions
{
	extension(MidiWriter writer)
	{
		public void WriteMobilePhoneControlMessage(byte phoneId, byte deviceClassId, byte deviceIndex, byte cmdId, ReadOnlySpan<byte> dataBytes)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.UniversalRealTime, phoneId, 0x0C, 0x00,
			[
				deviceClassId,
				deviceIndex,
				cmdId,
				..dataBytes
			]);
		}
	}
}
