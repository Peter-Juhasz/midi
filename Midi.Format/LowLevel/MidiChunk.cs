using System.Collections.Immutable;

namespace Midi.Format.LowLevel;

public abstract record class MidiChunk();

public record class MidiHeader(MidiFormat Format, ushort NumberOfTracks, ushort Division) : MidiChunk
{
	public bool TryGetTicksPerQuarterNote(out ushort ticksPerQuarterNote)
	{
		int firstBit = (Division >> 15) & 1;
		if (firstBit == 0)
		{
			ticksPerQuarterNote = Division;
			return true;
		}

		ticksPerQuarterNote = 0;
		return false;
	}

	public bool TryGetSmpteTiming(out sbyte framesPerSecond, out byte ticksPerFrame)
	{
		int firstBit = (Division >> 15) & 1;
		if (firstBit == 1)
		{
			framesPerSecond = (sbyte)(-((Division >> 8) & 0x7F));
			ticksPerFrame = (byte)(Division & 0xFF);
			return true;
		}

		framesPerSecond = 0;
		ticksPerFrame = 0;
		return false;
	}
}

public record class MidiTrack(IImmutableList<MidiTrackEvent> Events) : MidiChunk;

public enum MidiFormat : ushort
{
	SingleTrack = 0,
	MultiTrackSynchronous = 1,
	MultiTrackAsynchronous = 2
}
