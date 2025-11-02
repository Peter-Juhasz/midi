using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Midi.Format.Tests")]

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
	public static int GetParameterCount(byte status)
	{
		var messageType = status & 0xF0;
		return messageType switch
		{
			// sytem message
			0xF0 => -1,

			// reserved
			0xF4 or 0xF5 or 0xF9 or 0xFD => 0,

			// note off, note on, polyphonic key pressure, control change, pitch bend
			<= 0xAF => 2,

			// control messages
			>= 0xB0 and <= 0xBF => 2,

			// program change, channel pressure
			>= 0xC0 and <= 0xDF => 1,

			// pitch bend
			>= 0xE0 and <= 0xEF => 2,

			// song position pointer
			0xF2 => 2,

			// song select
			0xF3 => 1,

			// tune request
			0xF6 => 0,

			// end of exclusive
			0xF7 => 0,

			// timing clock
			0xF8 => 0,

			// start
			0xFA => 0,
			// continue
			0xFB => 0,
			// stop
			0xFC => 0,

			// active sensing
			0xFE => 0,
			// system reset
			0xFF => 0,

			_ => throw new NotImplementedException($"MIDI event parameter {status} count not implemented."),
		};
	}
}
