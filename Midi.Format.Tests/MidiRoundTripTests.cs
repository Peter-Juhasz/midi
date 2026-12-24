using Midi.Format.Extensions.GM;
using Midi.Format.LowLevel;
using Midi.Format.Model;
using System.Buffers;

namespace Midi.Format.Tests;

[TestClass]
public sealed class MidiRoundTripTests
{
	private const string NoteTrack = "4D54726B 0000000C 00903C40 60803C40 00FF2F00";

	// tempo, time signature, GM system on, Yamaha system exclusive, end of track
	private const string ConductorTrack = "4D54726B 00000022 00FF510307A120 00FF580404021808 00F0057E7F0901F7 00F00443104CF7 00FF2F00";

	private const string SingleTrackFile = "4D546864 00000006 0000 0001 0060" + NoteTrack;

	private const string MultiTrackFile = "4D546864 00000006 0001 0003 0060" + ConductorTrack + NoteTrack + NoteTrack;

	private static byte[] Hex(string value) => Convert.FromHexString(value.Replace(" ", ""));

	private static string Write(Action<MidiWriter> write)
	{
		var buffer = new ArrayBufferWriter<byte>();
		write(new(buffer));
		return Convert.ToHexString(buffer.WrittenSpan);
	}

	private static void AssertHex(string expected, string actual) => Assert.AreEqual(expected.Replace(" ", ""), actual);

	[TestMethod]
	public void Read_MultipleTracks_KeepsEventsWithinTheirTrack()
	{
		var file = new MidiReader().Read(Hex(MultiTrackFile));

		Assert.HasCount(3, file.Tracks);
		Assert.HasCount(5, file.Tracks[0].Events);
		Assert.HasCount(3, file.Tracks[1].Events);
		Assert.HasCount(3, file.Tracks[2].Events);
		Assert.AreEqual(0x60, file.Tracks[2].Events[1].DeltaTime);
	}

	[TestMethod]
	[DataRow(SingleTrackFile)]
	[DataRow(MultiTrackFile)]
	public void RoundTrip_LowLevel(string hex)
	{
		var file = new MidiReader().Read(Hex(hex));

		var actual = Write(writer =>
		{
			writer.WriteHeader(file.Header);
			foreach (var track in file.Tracks)
			{
				writer.WriteTrack(track);
			}
		});

		AssertHex(hex, actual);
	}

	[TestMethod]
	[DataRow(SingleTrackFile)]
	[DataRow(MultiTrackFile)]
	public void RoundTrip_Model(string hex)
	{
		var file = new MidiReader().Read(Hex(hex));

		var actual = Write(writer =>
		{
			writer.WriteHeader(file.Header);
			foreach (var track in file.Tracks)
			{
				writer.WriteTrack(track.Events.Select(static e => e.ToModel()));
			}
		});

		AssertHex(hex, actual);
	}

	[TestMethod]
	public void WriteTrack_AllOverloads_WriteLength()
	{
		var track = new MidiReader().Read(Hex(SingleTrackFile)).Tracks[0];
		var lowLevel = track.Events.ToArray();
		var model = track.Events.Select(static e => e.ToModel()).ToArray();

		AssertHex(NoteTrack, Write(w => w.WriteTrack(track)));
		AssertHex(NoteTrack, Write(w => w.WriteTrack(lowLevel.AsEnumerable())));
		AssertHex(NoteTrack, Write(w => w.WriteTrack(new ReadOnlyMemory<LowLevel.MidiTrackEvent>(lowLevel))));
		AssertHex(NoteTrack, Write(w => w.WriteTrack(model.AsEnumerable())));
		AssertHex(NoteTrack, Write(w => w.WriteTrack(new ReadOnlyMemory<Model.MidiTrackEvent>(model))));
		AssertHex(NoteTrack, Write(w => w.WriteTrack(trackWriter =>
		{
			foreach (var @event in lowLevel)
			{
				trackWriter.WriteEvent(@event);
			}
		})));
	}

	[TestMethod]
	[DataRow(0xF0)]
	[DataRow(0xF7)]
	public void WriteEvent_SystemExclusive_WritesMultiByteLength(int status)
	{
		var data = new byte[200];
		var actual = Write(w => w.WriteEvent(new MidiEventData(Status: (byte)status, Data: data)));
		AssertHex($"{status:X2} 8148" + Convert.ToHexString(data), actual);
	}

	[TestMethod]
	public void WriteSystemExclusive_LengthIncludesTerminator()
	{
		AssertHex("F0 04 43 10 4C F7", Write(static w => w.WriteSystemExclusiveEvent(0x43, [0x10, 0x4C])));
		AssertHex("F0 05 43 01 02 10 F7", Write(static w => w.WriteSystemExclusiveEvent(0x43, 0x01, 0x02, [0x10])));
		AssertHex("F0 06 43 01 02 03 10 F7", Write(static w => w.WriteSystemExclusiveEvent(0x43, 0x01, 0x02, 0x03, [0x10])));
	}

	[TestMethod]
	public void WriteSystemExclusive_RequestsLargeEnoughBuffer()
	{
		var buffer = new ExactBufferWriter();
		new MidiWriter(buffer).WriteSystemExclusiveEvent(0x43, [0x10, 0x4C]);
		AssertHex("F0 04 43 10 4C F7", Convert.ToHexString([.. buffer.Written]));
	}

	[TestMethod]
	public void ToModel_GeneralMidiSystemMessages()
	{
		Assert.AreEqual(new SystemOnMessage(DeviceId: 0x7F), ToModel("7E7F0901F7"));
		Assert.AreEqual(new SystemOffMessage(DeviceId: 0x10), ToModel("7E100902F7"));

		// extra data or another manufacturer is not a general midi message
		Assert.IsInstanceOfType<MidiSystemExclusiveEvent>(ToModel("7E7F090100F7"));
		Assert.IsInstanceOfType<MidiSystemExclusiveEvent>(ToModel("437F0901F7"));

		static MidiEvent ToModel(string data) => new MidiEventData(Status: 0xF0, Data: Hex(data)).ToModel();
	}

	// returns spans of exactly the requested size, unlike ArrayBufferWriter, which over-allocates
	private sealed class ExactBufferWriter : IBufferWriter<byte>
	{
		private byte[] _current = [];

		public List<byte> Written { get; } = [];

		public void Advance(int count) => Written.AddRange(_current.AsSpan(0, count));

		public Memory<byte> GetMemory(int sizeHint = 0) => _current = new byte[Math.Max(sizeHint, 1)];

		public Span<byte> GetSpan(int sizeHint = 0) => GetMemory(sizeHint).Span;
	}
}
