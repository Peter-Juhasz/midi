
using Midi;
using Midi.Format.LowLevel;
using Midi.Format.Model;

var file = File.ReadAllBytes("rock2.mid");
var reader = new MidiReader();
var midi = reader.Read(file);

Console.WriteLine($"MIDI Format: {midi.Header.Format}");
Console.WriteLine($"Number of Tracks: {midi.Header.NumberOfTracks}");
Console.WriteLine($"Division: {midi.Header.Division}");

foreach (var track in midi.Tracks)
{
	Console.WriteLine($"Track length: {track.Events.Count} events");
}


foreach (var channel in midi.Tracks.SelectMany(t => t.Events).Select(e => e.Event.ToModel()).OfType<ChannelMidiEvent>().GroupBy(c => c.Channel).OrderBy(g => g.Key))
{
	Console.WriteLine($"Channel {channel.Key}: {channel.Count()} events");
}
