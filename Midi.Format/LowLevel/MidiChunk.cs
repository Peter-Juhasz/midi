using System.Collections.Immutable;

namespace Midi.Format.LowLevel;

public abstract record class MidiChunk();

public record class MidiHeader(MidiFormat Format, ushort NumberOfTracks, ushort Division) : MidiChunk;

public record class MidiTrack(IImmutableList<MidiTrackEvent> Events) : MidiChunk;

public enum MidiFormat : ushort
{
	SingleTrack = 0,
	MultiTrackSynchronous = 1,
	MultiTrackAsynchronous = 2
}
