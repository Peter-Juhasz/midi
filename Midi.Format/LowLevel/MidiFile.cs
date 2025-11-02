
using System.Collections.Immutable;

namespace Midi.Format.LowLevel;

public record class MidiFile(
	MidiHeader Header,
	IImmutableList<MidiTrack> Tracks
);
