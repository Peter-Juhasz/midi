using Midi.Format.Model;
using System.Buffers;
using System.Buffers.Binary;

namespace Midi.Format.LowLevel;

public class MidiWriter(IBufferWriter<byte> writer)
{
	private void WriteTrackHeader() => writer.Write("MTrk"u8);

	public void WriteHeader(MidiHeader header)
	{
		writer.Write("MThd"u8);
		writer.WriteBigEndian((uint)6); // Header length is always 6
		writer.WriteBigEndian((ushort)header.Format);
		writer.WriteBigEndian(header.NumberOfTracks);
		writer.WriteBigEndian(header.Division);
	}

	public void WriteTrack(Action<MidiWriter> writeAction)
	{
		WriteTrackHeader();
		writeAction(this);
	}

	public void WriteTrack(ReadOnlyMemory<MidiEventData> events)
	{
		WriteTrackHeader();
		foreach (var @event in events.Span)
		{
			WriteEvent(@event);
		}
	}

	public void WriteTrack(IEnumerable<MidiEventData> events)
	{
		WriteTrackHeader();
		foreach (var @event in events)
		{
			WriteEvent(@event);
		}
	}

	public void WriteTrack(ReadOnlyMemory<MidiEvent> events)
	{
		WriteTrackHeader();
		foreach (var @event in events.Span)
		{
			WriteEvent(@event);
		}
	}

	public void WriteTrack(IEnumerable<MidiEvent> events)
	{
		WriteTrackHeader();
		foreach (var @event in events)
		{
			WriteEvent(@event);
		}
	}

	public void WriteEvent(MidiEventData @event)
	{
		var buffer = writer.GetSpan(1 + @event.Data.Length);
		buffer[0] = @event.Status;
		@event.Data.Span.CopyTo(buffer[1..]);
		writer.Advance(1 + @event.Data.Length);
	}

	public void WriteEvent(byte status)
	{
		var buffer = writer.GetSpan(1);
		buffer[0] = status;
		writer.Advance(1);
	}

	public void WriteEvent(byte status, byte argument1)
	{
		var buffer = writer.GetSpan(2);
		buffer[0] = status;
		buffer[1] = argument1;
		writer.Advance(2);
	}

	public void WriteEvent(byte status, byte argument1, byte argument2)
	{
		var buffer = writer.GetSpan(3);
		buffer[0] = status;
		buffer[1] = argument1;
		buffer[2] = argument2;
		writer.Advance(3);
	}

	public void WriteEvent(MidiEvent @event)
	{
		@event.WriteTo(this);
	}
}

file static partial class Extensions
{
	extension<T>(T writer) where T : IBufferWriter<byte>
	{
		public void WriteBigEndian(ushort value)
		{
			var buffer = writer.GetSpan(sizeof(ushort));
			BinaryPrimitives.WriteUInt16BigEndian(buffer, value);
			writer.Advance(sizeof(ushort));
		}

		public void WriteBigEndian(uint value)
		{
			var buffer = writer.GetSpan(sizeof(uint));
			BinaryPrimitives.WriteUInt32BigEndian(buffer, value);
			writer.Advance(sizeof(uint));
		}
	}
}