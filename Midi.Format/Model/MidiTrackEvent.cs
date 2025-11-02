namespace Midi.Format.Model;

public readonly record struct MidiTrackEvent(int DeltaTime, MidiEvent Event);
