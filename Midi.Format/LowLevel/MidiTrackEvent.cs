// https://midi.org/expanded-midi-1-0-messages-list
// https://midi.org/midi-1-0-control-change-messages

namespace Midi.Format.LowLevel;

public readonly record struct MidiTrackEvent(
	int DeltaTime,
	MidiEventData Event
);

public readonly record struct MidiEventData(
	byte Status,
	ReadOnlyMemory<byte> Data
)
{
	/// <summary>
	/// Gets the number of data bytes which follow a status byte in a MIDI message, or -1 if the length is variable.
	/// </summary>
	/// <remarks>
	/// In files, 0xF7 and 0xFF have a different meaning (escape and meta event), and are followed by variable length data.
	/// </remarks>
	public static int GetParameterCount(byte status) => status switch
	{
		// data bytes
		< 0x80 => throw new ArgumentOutOfRangeException(nameof(status), status, "Not a status byte."),

		// note off, note on, polyphonic key pressure, control change
		<= 0xBF => 2,

		// program change, channel pressure
		<= 0xDF => 1,

		// pitch bend
		<= 0xEF => 2,

		// system exclusive
		0xF0 => -1,

		// time code quarter frame, song select
		0xF1 or 0xF3 => 1,

		// song position pointer
		0xF2 => 2,

		// tune request, end of exclusive, real time messages, reserved
		_ => 0,
	};
}
