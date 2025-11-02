using Midi.Format.LowLevel;

namespace Midi.Format.Extensions.GM;

// https://drive.google.com/file/d/19ae3pfH5-alttTamM8utnLTnOx3-TrgY/view

public static partial class MobilePhoneControlMessageExtensions
{
	extension(MidiWriter writer)
	{
		public void WriteGeneralMidiSystemOn(byte deviceId = 0x7F)
		{
			writer.WriteSystemExclusiveEvent(0x7F, deviceId, 0x09, 0x01, []);
		}

		public void WriteGeneralMidiSystemOff(byte deviceId = 0x7F)
		{
			writer.WriteSystemExclusiveEvent(0x7F, deviceId, 0x09, 0x02, []);
		}

		public void WriteGeneralMidiMidiMasterTuning(byte deviceId, byte masterTuneLsb, byte masterTuneMsb)
		{
			writer.WriteSystemExclusiveEvent(0x7F,
			[
				deviceId,
				0x04,
				0x01,
				masterTuneLsb,
				masterTuneMsb,
			]);
		}
	}
}
