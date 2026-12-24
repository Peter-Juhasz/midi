using Midi.Format.LowLevel;
using Midi.Format.Model;
using System.Buffers;
using System.Text;

namespace Midi.Format.Tests;

[TestClass]
public sealed class MidiModelWriteTests
{
	private static string Write(Action<MidiWriter> write)
	{
		var buffer = new ArrayBufferWriter<byte>();
		write(new(buffer));
		return Convert.ToHexString(buffer.WrittenSpan);
	}

	private static string Write(MidiEvent @event) => Write(w => w.WriteEvent(@event));

	private static MidiEvent ReadModel(string hex)
	{
		ReadOnlyMemory<byte> data = Convert.FromHexString(hex);
		byte? runningStatus = null;
		return MidiReader.ReadMidiEvent(ref data, ref runningStatus).ToModel();
	}

	public static IEnumerable<object[]> InvalidEvents =>
	[
		[MidiEventFactory.NoteOn(0, 60, 64)],
		[MidiEventFactory.NoteOff(17, 60, 64)],
		[MidiEventFactory.NoteOn(1, 128, 64)],
		[MidiEventFactory.NoteOn(1, 256, 64)],
		[MidiEventFactory.NoteOn(1, 60, -1)],
		[MidiEventFactory.NoteOff(1, 60, 128)],
		[MidiEventFactory.PolyphonicAftertouch(1, 60, 128)],
		[MidiEventFactory.ControlModeChange(1, 128, 0)],
		[MidiEventFactory.ControlModeChange(1, 0, 128)],
		[MidiEventFactory.ProgramChange(1, 128)],
		[MidiEventFactory.Aftertouch(1, 128)],
		[MidiEventFactory.PitchBend(1, 128, 0)],
		[MidiEventFactory.PitchBend(1, 0, 128)],
		[MidiEventFactory.SongSelect(128)],
		[MidiEventFactory.MidiChannelPrefix(0)],
		[MidiEventFactory.MidiChannelPrefix(17)],
	];

	[TestMethod]
	[DynamicData(nameof(InvalidEvents))]
	public void Write_OutOfRange_Throws(MidiEvent @event) =>
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Write(@event));

	[TestMethod]
	public void Write_RangeLimits()
	{
		Assert.AreEqual("900000", Write(MidiEventFactory.NoteOn(1, 0, 0)));
		Assert.AreEqual("9F7F7F", Write(MidiEventFactory.NoteOn(16, 127, 127)));
		Assert.AreEqual("EF7F7F", Write(MidiEventFactory.PitchBend(16, 127, 127)));
	}

	[TestMethod]
	public void Text_AllBytes_RoundTrip()
	{
		var bytes = Enumerable.Range(0, 256).Select(static i => (byte)i).ToArray();
		for (var type = 1; type <= 7; type++)
		{
			var hex = $"FF{type:X2}8200" + Convert.ToHexString(bytes);
			Assert.AreEqual(hex, Write(ReadModel(hex)));
		}
	}

	[TestMethod]
	public void Text_Latin1()
	{
		Assert.AreEqual("FF0104436166E9", Write(MidiEventFactory.Text("Café")));
		Assert.AreEqual(new TextMetaEvent(Text: "Café"), ReadModel("FF0104436166E9"));
	}

	[TestMethod]
	public void Text_UnsupportedCharacter_Throws() =>
		Assert.ThrowsExactly<EncoderFallbackException>(static () => Write(MidiEventFactory.Text("日本")));

	[TestMethod]
	public void Text_Long_DoesNotOverflowStack()
	{
		var hex = Write(MidiEventFactory.Lyric(new string('a', 4_000_000)));
		Assert.AreEqual(2 * (4_000_000 + 2 + 4), hex.Length);
	}

	[TestMethod]
	public void MidiChannelPrefix_IsOneBased()
	{
		Assert.AreEqual(new MidiChannelPrefixMetaEvent(Channel: 1), ReadModel("FF200100"));
		Assert.AreEqual(new MidiChannelPrefixMetaEvent(Channel: 16), ReadModel("FF20010F"));
		Assert.AreEqual("FF200100", Write(MidiEventFactory.MidiChannelPrefix(1)));
		Assert.AreEqual("FF20010F", Write(MidiEventFactory.MidiChannelPrefix(16)));

		// an invalid channel is preserved as a generic meta event
		Assert.IsInstanceOfType<MidiMetaEvent>(ReadModel("FF200110"));
		Assert.AreEqual("FF200110", Write(ReadModel("FF200110")));
	}

	public static IEnumerable<object[]> SystemMessages =>
	[
		[MidiEventFactory.SongSelect(5), "F305"],
		[MidiEventFactory.TuneRequest, "F6"],
		[MidiEventFactory.TimingClock, "F8"],
		[MidiEventFactory.Start, "FA"],
		[MidiEventFactory.Continue, "FB"],
		[MidiEventFactory.Stop, "FC"],
		[MidiEventFactory.ActiveSensing, "FE"],
		[MidiEventFactory.Raw(0xF2, new byte[] { 0x01, 0x02 }), "F20102"],
	];

	[TestMethod]
	[DynamicData(nameof(SystemMessages))]
	public void SystemMessage_IsEscapedOnlyInTrack(MidiEvent @event, string expected)
	{
		Assert.AreEqual(expected, Write(@event));

		var buffer = new ArrayBufferWriter<byte>();
		var writer = new MidiWriter(buffer);
		writer.WriteHeader(new MidiHeader(Format: MidiFormat.SingleTrack, NumberOfTracks: 1, Division: 96));
		writer.WriteTrack([new Model.MidiTrackEvent(DeltaTime: 0, Event: @event), new Model.MidiTrackEvent(DeltaTime: 0, Event: MidiEventFactory.EndOfTrack)]);

		var events = new MidiReader().Read(buffer.WrittenMemory).Tracks[0].Events;
		Assert.HasCount(2, events);
		Assert.AreEqual(0xF7, events[0].Event.Status);
		Assert.AreEqual(expected, Convert.ToHexString(events[0].Event.Data.Span));
	}
}
