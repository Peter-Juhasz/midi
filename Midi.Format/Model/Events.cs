using Midi.Format.Extensions.GM;
using Midi.Format.LowLevel;
using System.Buffers.Binary;

namespace Midi.Format.Model;

// https://midi.org/expanded-midi-1-0-messages-list
// https://midi.org/midi-1-0-control-change-messages

public abstract record class MidiEvent()
{
	public abstract void WriteTo(MidiWriter writer);
}

public record class RawMidiEvent(byte Status, ReadOnlyMemory<byte> Data) : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(new MidiEventData(Status, Data));
}

public record class MidiSystemExclusiveEvent(byte Status, ReadOnlyMemory<byte> Data) : RawMidiEvent(Status, Data);

public record class MidiMetaEvent(byte Status, byte Type, ReadOnlyMemory<byte> Data) : RawMidiEvent(Status, Data)
{
	public override void WriteTo(MidiWriter writer) => writer.WriteMetaEvent(Type, Data.Span);
}

public abstract record class ChannelMidiEvent(int Channel) : MidiEvent;

public record class NoteOffEvent(int Channel, int NoteNumber, int Velocity) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0x80 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(NoteNumber), MidiValue.ToDataByte(Velocity));
}

public record class NoteOnEvent(int Channel, int NoteNumber, int Velocity) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0x90 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(NoteNumber), MidiValue.ToDataByte(Velocity));
}

public record class PolyphonicAftertouchEvent(int Channel, int NoteNumber, int Pressure) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xA0 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(NoteNumber), MidiValue.ToDataByte(Pressure));
}

public record class ProgramChangeEvent(int Channel, byte ProgramNumber) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xC0 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(ProgramNumber));
}

public record class AftertouchEvent(int Channel, int Pressure) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xD0 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(Pressure));
}

public record class PitchBendEvent(int Channel, byte LSB, byte MSB) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xE0 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(LSB), MidiValue.ToDataByte(MSB));
}

public record class ControlModeChangeEvent(int Channel, byte ControlNumber, int Value) : ChannelMidiEvent(Channel)
{
	public byte GetStatus() => (byte)(0xB0 | MidiValue.ToChannelNumber(Channel));

	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(GetStatus(), MidiValue.ToDataByte(ControlNumber), MidiValue.ToDataByte(Value));
}

public record class SongSelectEvent(int SongNumber) : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteEvent(0xF3, MidiValue.ToDataByte(SongNumber));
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

public static partial class MidiEventFactory
{
	public static RawMidiEvent Status(byte status) => new(status, default);

	public static RawMidiEvent Raw(byte status, ReadOnlyMemory<byte> data) => new(status, data);


	public static NoteOffEvent NoteOff(int channel, int noteNumber, int velocity) => new(channel, noteNumber, velocity);

	public static NoteOnEvent NoteOn(int channel, int noteNumber, int velocity) => new(channel, noteNumber, velocity);

	public static PolyphonicAftertouchEvent PolyphonicAftertouch(int channel, int noteNumber, int pressure) => new(channel, noteNumber, pressure);

	public static ControlModeChangeEvent ControlModeChange(int channel, byte controlNumber, int value) => new(channel, controlNumber, value);

	public static ProgramChangeEvent ProgramChange(int channel, byte programNumber) => new(channel, programNumber);

	public static AftertouchEvent Aftertouch(int channel, int pressure) => new(channel, pressure);

	public static PitchBendEvent PitchBend(int channel, byte lsb, byte msb) => new(channel, lsb, msb);


	public static SongSelectEvent SongSelect(int songNumber) => new(songNumber);

	public static TuneRequestEvent TuneRequest { get; } = new();

	public static EndOfExclusiveEvent EndOfExclusive { get; } = new();

	public static TimingClockEvent TimingClock { get; } = new();

	public static StartEvent Start { get; } = new();

	public static ContinueEvent Continue { get; } = new();

	public static StopEvent Stop { get; } = new();

	public static ActiveSensingEvent ActiveSensing { get; } = new();
}

public static partial class Extensions
{
	extension(MidiEventData data)
	{
		public MidiEvent ToModel()
		{
			// system exclusive events
			if (data.Status is 0xF0)
			{
				if (GeneralMidiSystemMessageParser.TryParse(data, out var gmEvent))
				{
					return gmEvent;
				}

				return new MidiSystemExclusiveEvent(data.Status, data.Data);
			}

			// meta events
			if (data.Status is 0xFF)
			{
				if (!data.TryGetMetaEvent(out var metaType, out var metaData))
				{
					throw new InvalidOperationException("Invalid meta event.");
				}

				return metaType switch
				{
					0x00 when metaData.Length == 2 => MidiEventFactory.SequenceNumber(BinaryPrimitives.ReadUInt16BigEndian(metaData.Span)),
					0x01 => MidiEventFactory.Text(MidiValue.GetString(metaData.Span)),
					0x02 => MidiEventFactory.CopyrightNotice(MidiValue.GetString(metaData.Span)),
					0x03 => MidiEventFactory.SequenceOrTrackName(MidiValue.GetString(metaData.Span)),
					0x04 => MidiEventFactory.InstrumentName(MidiValue.GetString(metaData.Span)),
					0x05 => MidiEventFactory.Lyric(MidiValue.GetString(metaData.Span)),
					0x06 => MidiEventFactory.Marker(MidiValue.GetString(metaData.Span)),
					0x07 => MidiEventFactory.CuePoint(MidiValue.GetString(metaData.Span)),
					0x20 when metaData.Span is [<= 0x0F and var channel] => MidiEventFactory.MidiChannelPrefix(channel + 1),
					0x2F => MidiEventFactory.EndOfTrack,
					_ => new MidiMetaEvent(data.Status, data.TryGetMetaEventType(out var et) ? et : throw new InvalidOperationException(), data.TryGetMetaEventData(out var ed) ? ed : throw new InvalidOperationException()),
				};
			}

			// channel and other events
			return data.Status switch
			{
				>= 0x80 and <= 0x8F => MidiEventFactory.NoteOff(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0x90 and <= 0x9F => MidiEventFactory.NoteOn(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0xA0 and <= 0xAF => MidiEventFactory.PolyphonicAftertouch(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0xB0 and <= 0xBF => MidiEventFactory.ControlModeChange(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				>= 0xC0 and <= 0xCF => MidiEventFactory.ProgramChange(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0]),
				>= 0xD0 and <= 0xDF => MidiEventFactory.Aftertouch(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0]),
				>= 0xE0 and <= 0xEF => MidiEventFactory.PitchBend(data.TryGetChannel(out var c) ? c : throw new InvalidOperationException(), data.Data.Span[0], data.Data.Span[1]),
				0xF3 => MidiEventFactory.SongSelect(data.Data.Span[0]),
				0xF6 => MidiEventFactory.TuneRequest,
				// continuation of a system exclusive event, or escaped data
				0xF7 => new MidiSystemExclusiveEvent(data.Status, data.Data),
				0xF8 => MidiEventFactory.TimingClock,
				0xFA => MidiEventFactory.Start,
				0xFB => MidiEventFactory.Continue,
				0xFC => MidiEventFactory.Stop,
				0xFE => MidiEventFactory.ActiveSensing,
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

		public bool TryGetSystemExclusive(out byte manufacturer, out byte deviceId, out byte subId1, out byte subId2, out ReadOnlyMemory<byte> sysExData)
		{
			if (data.Status == 0xF0 || data.Status == 0xF7)
			{
				var payload = data.Data;
				if (payload.Length < 4)
				{
					manufacturer = default;
					deviceId = default;
					subId1 = default;
					subId2 = default;
					sysExData = default;
					return false;
				}

				manufacturer = payload.Span[0];
				deviceId = payload.Span[1];
				subId1 = payload.Span[2];
				subId2 = payload.Span[3];
				sysExData = payload[4..];
				return true;
			}

			manufacturer = default;
			deviceId = default;
			subId1 = default;
			subId2 = default;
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

	extension(LowLevel.MidiTrackEvent @event)
	{
		public Model.MidiTrackEvent ToModel() => new(@event.DeltaTime, @event.Event.ToModel());
	}
}