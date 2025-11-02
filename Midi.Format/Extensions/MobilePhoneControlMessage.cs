using Midi.Format.LowLevel;

namespace Midi.Format.Extensions;

// https://drive.google.com/file/d/19ae3pfH5-alttTamM8utnLTnOx3-TrgY/view

public static partial class MobilePhoneControlMessageExtensions
{
	extension(MidiWriter writer)
	{
		public void WriteMobilePhoneControlMessage(byte phoneId, byte deviceClassId, byte deviceIndex, byte cmdId, ReadOnlySpan<byte> dataBytes)
		{
			Span<byte> message = stackalloc byte[7 + dataBytes.Length];
			message[0] = 0x7F;
			message[1] = phoneId;
			message[2] = 0x0C;
			message[3] = 0x00;
			message[4] = deviceClassId;
			message[5] = deviceIndex;
			message[6] = cmdId;
			dataBytes.CopyTo(message[7..]);
			writer.WriteSystemExclusiveEvent(message);
		}
	}
}
