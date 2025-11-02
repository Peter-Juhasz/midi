using System.Collections.Immutable;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Midi.Format.Tests")]

namespace Midi.Format.LowLevel;

public record class MidiFile(
	MidiHeader Header,
	IImmutableList<MidiTrack> Tracks
);
