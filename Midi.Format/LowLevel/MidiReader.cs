using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Midi.Format.LowLevel;

// https://drive.google.com/file/d/1t4jcCCKoi5HMi7YJ6skvZfKcefLhhOgU/view

public class MidiReader
{
	public MidiFile Read(ReadOnlyMemory<byte> data)
	{
		var header = ReadHeader(data, out int readBytes);
		data = data[readBytes..];

		if (header.Format == MidiFormat.SingleTrack)
		{
			if (header.NumberOfTracks != 1)
			{
				throw new InvalidDataException("MIDI format 0 must have exactly one track.");
			}

			var track = ReadTrack(data, out int trackReadBytes);
			data = data[trackReadBytes..];
			if (data.Length > 0)
			{
				throw new InvalidDataException("Extra data found after single track MIDI data.");
			}

			return new MidiFile(header, [track]);
		}

		var tracks = new MidiTrack[header.NumberOfTracks];
		for (int i = 0; i < header.NumberOfTracks; i++)
		{
			var track = ReadTrack(data, out int trackReadBytes);
			tracks[i] = track;
			data = data[trackReadBytes..];
		}

		return new MidiFile(
			Header: header,
			Tracks: ImmutableCollectionsMarshal.AsImmutableArray(tracks)
		);
	}

	internal MidiHeader ReadHeader(ReadOnlyMemory<byte> data, out int readBytes)
	{
		if (data.Length < 14)
		{
			throw new InvalidDataException("Data too short to contain valid MIDI header.");
		}

		if (!data.Span.StartsWith("MThd"u8))
		{
			throw new InvalidDataException("Invalid MIDI header chunk.");
		}

		var length = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Span[4..8]);

		var format = (MidiFormat)BinaryPrimitives.ReadUInt16BigEndian(data.Span[8..10]);
		var numberOfTracks = BinaryPrimitives.ReadUInt16BigEndian(data.Span[10..12]);
		var division = BinaryPrimitives.ReadUInt16BigEndian(data.Span[12..14]);
		readBytes = 8 + length;

		return new MidiHeader(format, numberOfTracks, division);
	}

	internal MidiTrack ReadTrack(ReadOnlyMemory<byte> data, out int readBytes)
	{
		if (data.Length < 8)
		{
			throw new InvalidDataException("Data too short to contain valid MIDI track.");
		}

		if (!data.Span.StartsWith("MTrk"u8))
		{
			throw new InvalidDataException("Invalid MIDI track chunk.");
		}

		var length = BinaryPrimitives.ReadInt32BigEndian(data.Span[4..8]);
		if (data.Length < 8 + length)
		{
			throw new InvalidDataException("MIDI track data is shorter than specified length.");
		}

		var trackData = data.Slice(8, length);
		var events = new List<MidiTrackEvent>();
		var runningStatus = (byte?)null;

		while (trackData.Length > 0)
		{
			var deltaTime = ReadVariableLengthQuantity(ref trackData);
			var midiEvent = ReadMidiEvent(ref trackData, ref runningStatus);
			events.Add(new MidiTrackEvent(deltaTime, midiEvent));
		}

		readBytes = 8 + length;
		return new MidiTrack(events.ToImmutableList());
	}

	internal MidiEventData ReadMidiEvent(ref ReadOnlyMemory<byte> data, ref byte? runningStatus)
	{
		var status = data.Span[0];
		switch (status)
		{
			// Meta Event
			case 0xFF:
				{
					data = data[1..];
					var metaStarts = data;
					data = data[1..];
					var length = ReadVariableLengthQuantity(ref data);
					data = data[length..];
					var metaEnds = data;
					return new MidiEventData(status, metaStarts[..(metaStarts.Length - metaEnds.Length)]);
				}

			// System Exclusive Event
			case 0xF0 or 0xF7:
				{
					data = data[1..];
					var length = ReadVariableLengthQuantity(ref data);
					var sysExData = data[..length];
					data = data[length..];
					return new MidiEventData(status, sysExData);
				}

			default:
				{
					// running status, reuse the last status byte
					if ((status & 0x80) == 0)
					{
						if (runningStatus == null)
							throw new InvalidDataException("Running status used without a previous status byte.");

						status = runningStatus.Value;
					}
					else
					{
						data = data[1..];
					}

					var length = MidiEventData.GetParameterCount(status);
					if (length < 0)
						throw new InvalidDataException("Invalid MIDI event status byte.");

					var eventData = data[..length];
					var midiEvent = new MidiEventData(status, eventData);
					data = data[length..];
					runningStatus = status;
					return midiEvent;
				}
		}
	}

	internal static int ReadVariableLengthQuantity(ref ReadOnlyMemory<byte> data)
	{
		if (data.IsEmpty)
			throw new EndOfStreamException("No data available to read a variable-length quantity.");

		int result = 0;
		int bytesRead = 0;

		foreach (var b in data.Span)
		{
			// Shift existing 7 bits and add the lower 7 bits of this byte.
			// Check for potential overflow before shifting.
			if (result > (int.MaxValue >> 7))
				throw new InvalidDataException("Variable-length quantity is too large.");

			result = (result << 7) | (b & 0x7F);
			bytesRead++;

			// If MSB is clear, this is the last byte of the VLQ.
			if ((b & 0x80) == 0)
			{
				data = data[bytesRead..];
				return result;
			}

			// MIDI VLQs are at most 4 bytes (28 bits of payload).
			if (bytesRead == 4)
				throw new InvalidDataException("Variable-length quantity exceeds 4 bytes.");
		}

		// Ran out of data while continuation bit was still set.
		throw new EndOfStreamException("Truncated variable-length quantity.");
	}
}