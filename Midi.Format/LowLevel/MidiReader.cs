using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Midi.Format.LowLevel;

// https://drive.google.com/file/d/1t4jcCCKoi5HMi7YJ6skvZfKcefLhhOgU/view

public class MidiReader
{
	public MidiFile Read(ReadOnlyMemory<byte> data)
	{
		var header = ReadHeader(ref data);

		if (header.Format == MidiFormat.SingleTrack && header.NumberOfTracks != 1)
		{
			throw new InvalidDataException("MIDI format 0 must have exactly one track.");
		}

		var tracks = new MidiTrack[header.NumberOfTracks];
		for (int i = 0; i < tracks.Length; i++)
		{
			tracks[i] = ReadTrack(ref data);
		}

		if (header.Format == MidiFormat.SingleTrack)
		{
			// only unknown chunks are allowed after the track
			while (data.Length > 0)
			{
				ReadChunk(ref data, out var isTrack);
				if (isTrack)
				{
					throw new InvalidDataException("MIDI format 0 must have exactly one track.");
				}
			}
		}

		return new MidiFile(
			Header: header,
			Tracks: ImmutableCollectionsMarshal.AsImmutableArray(tracks)
		);
	}

	internal static MidiHeader ReadHeader(ref ReadOnlyMemory<byte> data)
	{
		if (!data.Span.StartsWith("MThd"u8))
		{
			throw new InvalidDataException("Invalid MIDI header chunk.");
		}

		// the header may be longer than 6 bytes in the future, additional data must be ignored
		var content = ReadChunk(ref data, out _).Span;
		if (content.Length < 6)
		{
			throw new InvalidDataException("Data too short to contain valid MIDI header.");
		}

		return new MidiHeader(
			Format: (MidiFormat)BinaryPrimitives.ReadUInt16BigEndian(content),
			NumberOfTracks: BinaryPrimitives.ReadUInt16BigEndian(content[2..]),
			Division: BinaryPrimitives.ReadUInt16BigEndian(content[4..])
		);
	}

	internal static MidiTrack ReadTrack(ref ReadOnlyMemory<byte> data)
	{
		// unknown chunks must be skipped
		ReadOnlyMemory<byte> trackData;
		bool isTrack;
		do
		{
			trackData = ReadChunk(ref data, out isTrack);
		}
		while (!isTrack);

		var events = new List<MidiTrackEvent>();
		var runningStatus = (byte?)null;

		while (trackData.Length > 0)
		{
			var deltaTime = ReadVariableLengthQuantity(ref trackData);
			var midiEvent = ReadMidiEvent(ref trackData, ref runningStatus);
			events.Add(new MidiTrackEvent(deltaTime, midiEvent));
		}

		return new MidiTrack(events.ToImmutableList());
	}

	private static ReadOnlyMemory<byte> ReadChunk(ref ReadOnlyMemory<byte> data, out bool isTrack)
	{
		if (data.Length < 8)
		{
			throw new InvalidDataException("Data too short to contain valid MIDI chunk.");
		}

		isTrack = data.Span.StartsWith("MTrk"u8);

		var length = BinaryPrimitives.ReadUInt32BigEndian(data.Span[4..8]);
		data = data[8..];
		if (length > data.Length)
		{
			throw new InvalidDataException("MIDI chunk data is shorter than specified length.");
		}

		return ReadBytes(ref data, (int)length);
	}

	private static ReadOnlyMemory<byte> ReadBytes(ref ReadOnlyMemory<byte> data, int length)
	{
		if (length > data.Length)
		{
			throw new InvalidDataException("MIDI event data is truncated.");
		}

		var result = data[..length];
		data = data[length..];
		return result;
	}

	internal static MidiEventData ReadMidiEvent(ref ReadOnlyMemory<byte> data, ref byte? runningStatus)
	{
		if (data.IsEmpty)
		{
			throw new InvalidDataException("MIDI event is missing after delta time.");
		}

		var status = data.Span[0];
		switch (status)
		{
			// Meta Event
			case 0xFF:
				{
					data = data[1..];
					var metaStarts = data;
					ReadBytes(ref data, 1);
					var length = ReadVariableLengthQuantity(ref data);
					ReadBytes(ref data, length);
					return new MidiEventData(status, metaStarts[..(metaStarts.Length - data.Length)]);
				}

			// System Exclusive Event
			case 0xF0 or 0xF7:
				{
					data = data[1..];
					var length = ReadVariableLengthQuantity(ref data);
					return new MidiEventData(status, ReadBytes(ref data, length));
				}

			// other system messages can be stored only in an escape (0xF7) event
			case > 0xF0:
				throw new InvalidDataException("Invalid MIDI event status byte.");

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

					runningStatus = status;
					return new MidiEventData(status, ReadBytes(ref data, MidiEventData.GetParameterCount(status)));
				}
		}
	}

	internal static int ReadVariableLengthQuantity(ref ReadOnlyMemory<byte> data)
	{
		if (data.IsEmpty)
			throw new InvalidDataException("No data available to read a variable-length quantity.");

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
		throw new InvalidDataException("Truncated variable-length quantity.");
	}
}