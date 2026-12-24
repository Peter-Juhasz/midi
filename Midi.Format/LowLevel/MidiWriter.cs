using Midi.Format.Model;
using System.Buffers;
using System.Buffers.Binary;

namespace Midi.Format.LowLevel;

public class MidiWriter(IBufferWriter<byte> writer)
{
	// system messages must be escaped in tracks
	private bool IsTrack { get; init; }

	private void WriteTrackHeader() => writer.Write("MTrk"u8);

	public void WriteHeader(MidiHeader header)
	{
		writer.Write("MThd"u8);
		writer.WriteBigEndian((uint)6); // Header length is always 6
		writer.WriteBigEndian((ushort)header.Format);
		writer.WriteBigEndian(header.NumberOfTracks);
		writer.WriteBigEndian(header.Division);
	}

	public void WriteTrack(MidiTrack track) => WriteTrack(track.Events);

	/// <summary>
	/// Writes a track chunk. Events must be written to the writer passed to <paramref name="writeAction"/>,
	/// which buffers them, because the chunk length has to be written before the events.
	/// System common and real time messages are wrapped in an escape (0xF7) event.
	/// </summary>
	public void WriteTrack(Action<MidiWriter> writeAction)
	{
		var buffer = new ArrayBufferWriter<byte>();
		writeAction(new(buffer) { IsTrack = true });

		WriteTrackHeader();
		writer.WriteBigEndian((uint)buffer.WrittenCount);
		writer.Write(buffer.WrittenSpan);
	}

	public void WriteTrack(ReadOnlyMemory<LowLevel.MidiTrackEvent> events) => WriteTrack(trackWriter =>
	{
		foreach (var @event in events.Span)
		{
			trackWriter.WriteEvent(@event);
		}
	});

	public void WriteTrack(IEnumerable<LowLevel.MidiTrackEvent> events) => WriteTrack(trackWriter =>
	{
		foreach (var @event in events)
		{
			trackWriter.WriteEvent(@event);
		}
	});

	public void WriteTrack(ReadOnlyMemory<Model.MidiTrackEvent> events) => WriteTrack(trackWriter =>
	{
		foreach (var @event in events.Span)
		{
			trackWriter.WriteEvent(@event);
		}
	});

	public void WriteTrack(IEnumerable<Model.MidiTrackEvent> events) => WriteTrack(trackWriter =>
	{
		foreach (var @event in events)
		{
			trackWriter.WriteEvent(@event);
		}
	});

	public void WriteEvent(LowLevel.MidiTrackEvent trackEvent)
	{
		WriteVariableLengthQuantity(trackEvent.DeltaTime);
		WriteEvent(trackEvent.Event);
	}

	public void WriteEvent(Model.MidiTrackEvent trackEvent)
	{
		WriteVariableLengthQuantity(trackEvent.DeltaTime);
		WriteEvent(trackEvent.Event);
	}

	public void WriteEvent(MidiEventData @event)
	{
		if (@event.Status is not (0xF7 or 0xFF))
		{
			WriteEscape(@event.Status, 1 + @event.Data.Length);
		}

		writer.Write(@event.Status);

		// data of system exclusive events does not include the length, while data of meta events does
		if (@event.Status is 0xF0 or 0xF7)
		{
			WriteVariableLengthQuantity(@event.Data.Length);
		}

		writer.Write(@event.Data.Span);
	}

	public void WriteEvent(byte status)
	{
		WriteEscape(status, 1);
		var buffer = writer.GetSpan(1);
		buffer[0] = status;
		writer.Advance(1);
	}

	public void WriteEvent(byte status, byte argument1)
	{
		WriteEscape(status, 2);
		var buffer = writer.GetSpan(2);
		buffer[0] = status;
		buffer[1] = argument1;
		writer.Advance(2);
	}

	public void WriteEvent(byte status, byte argument1, byte argument2)
	{
		WriteEscape(status, 3);
		var buffer = writer.GetSpan(3);
		buffer[0] = status;
		buffer[1] = argument1;
		buffer[2] = argument2;
		writer.Advance(3);
	}

	private void WriteEscape(byte status, int length)
	{
		if (!IsTrack || status <= 0xF0)
		{
			return;
		}

		writer.Write(0xF7);
		WriteVariableLengthQuantity(length);
	}

	public void WriteEvent(MidiEvent @event)
	{
		@event.WriteTo(this);
	}

	public void WriteEvent(int deltaTime, Action<MidiWriter> writeAction)
	{
		WriteVariableLengthQuantity(deltaTime);
		writeAction(this);
	}

	public void WriteSystemExclusiveEvent(ReadOnlySpan<byte> data)
	{
		writer.Write(0xF0);
		WriteVariableLengthQuantity(data.Length);
		var buffer = writer.GetSpan(data.Length);
		data.CopyTo(buffer);
		writer.Advance(data.Length);
	}

	public void WriteSystemExclusiveEvent(byte manufacturerId, ReadOnlySpan<byte> data)
	{
		writer.Write(0xF0);
		WriteVariableLengthQuantity(2 + data.Length);
		var buffer = writer.GetSpan(2 + data.Length);
		buffer[0] = manufacturerId;
		data.CopyTo(buffer[1..]);
		buffer[1 + data.Length] = 0xF7;
		writer.Advance(1 + data.Length + 1);
	}

	public void WriteSystemExclusiveEvent(byte manufacturerId, byte deviceId, byte subId1, ReadOnlySpan<byte> data)
	{
		writer.Write(0xF0);
		WriteVariableLengthQuantity(4 + data.Length);
		var buffer = writer.GetSpan(4 + data.Length);
		buffer[0] = manufacturerId;
		buffer[1] = deviceId;
		buffer[2] = subId1;
		data.CopyTo(buffer[3..]);
		buffer[3 + data.Length] = 0xF7;
		writer.Advance(3 + data.Length + 1);
	}

	public void WriteSystemExclusiveEvent(byte manufacturerId, byte deviceId, byte subId1, byte subId2, ReadOnlySpan<byte> data)
	{
		writer.Write(0xF0);
		WriteVariableLengthQuantity(5 + data.Length);
		var buffer = writer.GetSpan(5 + data.Length);
		buffer[0] = manufacturerId;
		buffer[1] = deviceId;
		buffer[2] = subId1;
		buffer[3] = subId2;
		data.CopyTo(buffer[4..]);
		buffer[4 + data.Length] = 0xF7;
		writer.Advance(4 + data.Length + 1);
	}

	public void WriteMetaEvent(byte metaEventType, ReadOnlySpan<byte> data)
	{
		writer.Write(0xFF);
		writer.Write(metaEventType);
		WriteVariableLengthQuantity(data.Length);
		var buffer = writer.GetSpan(data.Length);
		data.CopyTo(buffer);
		writer.Advance(data.Length);
	}

	protected void WriteVariableLengthQuantity(int value)
	{
		var buffer = writer.GetSpan(4); // Max 4 bytes for VLQ
		int bytesWritten = WriteVariableLengthQuantity(buffer, value);
		writer.Advance(bytesWritten);
	}

	internal static int WriteVariableLengthQuantity(Span<byte> destination, int value)
	{
		if ((uint)value > 0x0FFFFFFF)
			throw new ArgumentOutOfRangeException(nameof(value), "VLQ must be in range 0..0x0FFFFFFF.");

		// Use the same buffer-building approach, then copy to the span.
		uint v = (uint)value;
		uint buffer = v & 0x7Fu;
		while ((v >>= 7) > 0)
		{
			buffer <<= 8;
			buffer |= 0x80u;
			buffer += (v & 0x7Fu);
		}

		// Determine how many bytes we need by walking the buffer once.
		int count = 1;
		uint tmp = buffer;
		while ((tmp & 0x80u) != 0)
		{
			tmp >>= 8;
			count++;
		}

		if (destination.Length < count)
			throw new ArgumentException("Destination span too small.", nameof(destination));

		// Emit bytes in order.
		for (int i = 0; i < count; i++)
		{
			destination[i] = (byte)(buffer & 0xFFu);
			if ((buffer & 0x80u) != 0)
				buffer >>= 8;
			else
				break;
		}

		return count;
	}
}

file static partial class Extensions
{
	extension<T>(T writer) where T : IBufferWriter<byte>
	{
		public void Write(byte value)
		{
			var buffer = writer.GetSpan(sizeof(byte));
			buffer[0] = value;
			writer.Advance(sizeof(byte));
		}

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