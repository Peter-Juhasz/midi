using Midi.Format.LowLevel;

namespace Midi.Format.Model;

public abstract record class MidiEvent()
{
	public abstract void WriteTo(MidiWriter writer);
}

public record class RawMidiEvent(byte Status, ReadOnlyMemory<byte> Data) : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(new MidiEventData(Status, Data));
}

public record class MidiSystemExclusiveEvent(byte Status, ReadOnlyMemory<byte> Data) : RawMidiEvent(Status, Data);

public record class MidiMetaEvent(byte Status, byte Type, ReadOnlyMemory<byte> Data) : RawMidiEvent(Status, Data);

public abstract record class ChannelMidiEvent(int Channel) : MidiEvent;

public record class NoteOffEvent(int Channel, int NoteNumber, int Velocity) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0x80 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), (byte)NoteNumber, (byte)Velocity);
}

public record class NoteOnEvent(int Channel, int NoteNumber, int Velocity) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0x90 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), (byte)NoteNumber, (byte)Velocity);
}

public record class PolyphonicAftertouchEvent(int Channel, int NoteNumber, int Pressure) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xA0 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), (byte)NoteNumber, (byte)Pressure);
}

public record class ProgramChangeEvent(int Channel, byte ProgramNumber) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xC0 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), ProgramNumber);
}

public record class AftertouchEvent(int Channel, int Pressure) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xD0 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), (byte)Pressure);
}

public record class PitchBendEvent(int Channel, byte LSB, byte MSB) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xE0 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), LSB, MSB);
}

public record class ControlModeChangeEvent(int Channel, byte ControlNumber, int Value) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xB0 | (Channel - 1));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), ControlNumber, (byte)Value);
}

public record class SongSelectEvent(int SongNumber) : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xF3, (byte)SongNumber);
}

public record class TuneRequestEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xF6);
}

public record class EndOfExclusiveEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xF7);
}

public record class TimingClockEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xF8);
}

public record class StartEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xFA);
}

public record class ContinueEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xFB);
}

public record class StopEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xFC);
}

public record class ActiveSensingEvent() : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xFE);
}

public static partial class Extensions
{
	extension(MidiEventData data)
	{
		public MidiEvent ToModel()
		{
			return data.Status switch
			{
				0xF0 or 0xF7 => new MidiSystemExclusiveEvent(data.Status, data.Data),
				0xFF => new MidiMetaEvent(data.Status, data.TryGetMetaEventType(out var et) ? et : throw new InvalidOperationException(), data.TryGetMetaEventData(out var ed) ? ed : throw new InvalidOperationException()),
				>= 0x80 and <= 0x8F => new NoteOffEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0x90 and <= 0x9F => new NoteOnEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0xA0 and <= 0xAF => new PolyphonicAftertouchEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0xB0 and <= 0xBF => new ControlModeChangeEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0xC0 and <= 0xCF => new ProgramChangeEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0]),
				>= 0xD0 and <= 0xDF => new AftertouchEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0]),
				>= 0xE0 and <= 0xEF => new PitchBendEvent(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				0xF3 => new SongSelectEvent(data.Data.Span[0]),
				0xF6 => new TuneRequestEvent(),
				0xF8 => new TimingClockEvent(),
				0xFA => new StartEvent(),
				0xFB => new ContinueEvent(),
				0xFC => new StopEvent(),
				0xFE => new ActiveSensingEvent(),
				_ => new RawMidiEvent(data.Status, data.Data),
			};
		}

		public bool TryGetChannel(out int channel)
		{
			if (data.Status <= 0xEF)
			{
				channel = (data.Status & 0x0F) + 1;
				return true;
			}

			channel = -1;
			return false;
		}

		public bool TryGetSystemExclusiveData(out ReadOnlyMemory<byte> sysExData)
		{
			if (data.Status == 0xF0 || data.Status == 0xF7)
			{
				var payload = data.Data;
				var length = MidiReader.ReadVariableLengthQuantity(ref payload);
				sysExData = payload[..length];
				return true;
			}

			sysExData = default;
			return false;
		}

		public bool TryGetMetaEvent(out byte type, out ReadOnlyMemory<byte> metaData)
		{
			var result1 = data.TryGetMetaEventType(out type);
			var result2 = data.TryGetMetaEventData(out metaData);
			return result1 && result2;
		}

		public bool TryGetMetaEventType(out byte type)
		{
			if (data.Status == 0xFF && data.Data.Length > 0)
			{
				type = data.Data.Span[0];
				return true;
			}

			type = 0;
			return false;
		}

		public bool TryGetMetaEventData(out ReadOnlyMemory<byte> metaData)
		{
			if (data.Status == 0xFF && data.Data.Length > 1)
			{
				var payload = data.Data[1..];
				var length = MidiReader.ReadVariableLengthQuantity(ref payload);
				metaData = payload[..length];
				return true;
			}

			metaData = ReadOnlyMemory<byte>.Empty;
			return false;
		}
	}
}