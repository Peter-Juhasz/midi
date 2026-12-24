using Midi.Format.LowLevel;
using Midi.Format.Model;

namespace Midi.Format.Tests;

[TestClass]
public sealed class MidiReaderFileTests
{
	private const string Header0 = "4D546864 00000006 0000 0001 0060";
	private const string Header1 = "4D546864 00000006 0001 0002 0060";
	private const string Track = "4D54726B 0000000C 00903C40 60803C40 00FF2F00";
	private const string Unknown = "58464948 00000003 010203";

	private static MidiFile Read(string hex) => new MidiReader().Read(Convert.FromHexString(hex.Replace(" ", "")));

	[TestMethod]
	[DataRow(Header0 + Unknown + Track, 1)]
	[DataRow(Header0 + Track + Unknown + Unknown, 1)]
	[DataRow(Header1 + Unknown + Track + Unknown + Unknown + Track + Unknown, 2)]
	public void Read_SkipsUnknownChunks(string hex, int expectedTracks)
	{
		var file = Read(hex);
		Assert.HasCount(expectedTracks, file.Tracks);
		foreach (var track in file.Tracks)
		{
			Assert.HasCount(3, track.Events);
		}
	}

	[TestMethod]
	public void Read_IgnoresAdditionalHeaderData()
	{
		var file = Read("4D546864 00000008 0000 0001 0060 FFFF" + Track);
		Assert.AreEqual(0x60, file.Header.Division);
		Assert.HasCount(1, file.Tracks);
	}

	[TestMethod]
	[DataRow("", DisplayName = "empty file")]
	[DataRow("4D546864 00000006 0000", DisplayName = "truncated header")]
	[DataRow("4D546864 00000004 0000 0001", DisplayName = "header too short")]
	[DataRow("4D546864 7FFFFFFF 0000 0001 0060", DisplayName = "header length too large")]
	[DataRow("4D546864 FFFFFFFF 0000 0001 0060", DisplayName = "header length above int range")]
	[DataRow(Header0, DisplayName = "missing track")]
	[DataRow(Header0 + Unknown, DisplayName = "only unknown chunk")]
	[DataRow(Header1 + Track, DisplayName = "fewer tracks than declared")]
	[DataRow(Header0 + Track + Track, DisplayName = "second track in format 0")]
	[DataRow(Header0 + Track + "0000", DisplayName = "trailing garbage in format 0")]
	[DataRow(Header0 + "4D54726B 00000010 00FF2F00", DisplayName = "track length too large")]
	[DataRow(Header0 + "4D54726B FFFFFFFF 00FF2F00", DisplayName = "track length above int range")]
	[DataRow(Header0 + "4D54726B 00000001 00", DisplayName = "delta time without event")]
	[DataRow(Header0 + "4D54726B 00000001 81", DisplayName = "truncated delta time")]
	[DataRow(Header0 + "4D54726B 00000003 00903C", DisplayName = "truncated channel event")]
	[DataRow(Header0 + "4D54726B 00000002 00FF", DisplayName = "meta event without type")]
	[DataRow(Header0 + "4D54726B 00000003 00FF01", DisplayName = "meta event without length")]
	[DataRow(Header0 + "4D54726B 00000005 00FF010441", DisplayName = "truncated meta event")]
	[DataRow(Header0 + "4D54726B 00000004 00F00443", DisplayName = "truncated system exclusive")]
	[DataRow(Header0 + "4D54726B 00000002 00F8", DisplayName = "real time event in track")]
	public void Read_Malformed_ThrowsInvalidData(string hex)
	{
		Assert.ThrowsExactly<InvalidDataException>(() => Read(hex));
	}

	[TestMethod]
	[DataRow("00FF0000", 0x00)]
	[DataRow("00FF2000", 0x20)]
	public void ToModel_MetaEventWithUnexpectedLength_IsGeneric(string @event, int expectedType)
	{
		var file = Read(Header0 + "4D54726B 00000004" + @event);
		var model = file.Tracks[0].Events[0].Event.ToModel();
		Assert.IsInstanceOfType<MidiMetaEvent>(model);
		Assert.AreEqual(expectedType, ((MidiMetaEvent)model).Type);
	}
}
