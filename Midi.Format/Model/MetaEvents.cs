using Midi.Format.LowLevel;
using System.Buffers.Binary;
using System.Text;

namespace Midi.Format.Model;

public record class SequenceNumberMetaEvent(ushort SequenceNumber) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[2];
		BinaryPrimitives.WriteUInt16BigEndian(bytes, SequenceNumber);
		writer.WriteMetaEvent(0x00, bytes);
	}
}

public record class TextMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x01, bytes);
	}
}

public record class CopyrightNoticeMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x02, bytes);
	}
}

public record class SequenceOrTrackNameMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x03, bytes);
	}
}

public record class InstrumentNameMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x04, bytes);
	}
}

public record class LyricMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x05, bytes);
	}
}

public record class MarkerMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x06, bytes);
	}
}

public record class CuePointMetaEvent(string Text) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		Span<byte> bytes = stackalloc byte[Text.Length];
		Ascii.FromUtf16(Text, bytes, out _);
		writer.WriteMetaEvent(0x07, bytes);
	}
}

public record class MidiChannelPrefixMetaEvent(int Channel) : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		writer.WriteMetaEvent(0x20, [(byte)Channel]);
	}
}

public record class EndOfTrackMetaEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer)
	{
		writer.WriteMetaEvent(0x2F, []);
	}
}

public static partial class MidiEventFactory
{
	public static SequenceNumberMetaEvent SequenceNumber(ushort sequenceNumber) => new(sequenceNumber);

	public static TextMetaEvent Text(string text) => new(text);

	public static CopyrightNoticeMetaEvent CopyrightNotice(string text) => new(text);

	public static SequenceOrTrackNameMetaEvent SequenceOrTrackName(string text) => new(text);

	public static InstrumentNameMetaEvent InstrumentName(string text) => new(text);

	public static LyricMetaEvent Lyric(string text) => new(text);

	public static MarkerMetaEvent Marker(string text) => new(text);

	public static CuePointMetaEvent CuePoint(string text) => new(text);

	public static MidiChannelPrefixMetaEvent MidiChannelPrefix(int channel) => new(channel);

	public static EndOfTrackMetaEvent EndOfTrack { get; } = new();
}