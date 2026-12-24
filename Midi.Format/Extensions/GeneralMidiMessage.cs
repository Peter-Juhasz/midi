using Midi.Format.LowLevel;
using Midi.Format.Model;
using System.Diagnostics.CodeAnalysis;

namespace Midi.Format.Extensions.GM;

// https://drive.google.com/file/d/19ae3pfH5-alttTamM8utnLTnOx3-TrgY/view

public record class SystemOnMessage(byte DeviceId = 0x7F) : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteGeneralMidiSystemOn(DeviceId);
}

public record class SystemOffMessage(byte DeviceId = 0x7F) : MidiEvent
{
	public override void WriteTo(MidiWriter writer) => writer.WriteGeneralMidiSystemOff(DeviceId);
}

public class GeneralMidiSystemMessageParser : ISystemMessageParser
{
	public static bool TryParse(MidiEventData data, [NotNullWhen(true)] out MidiEvent? @event)
	{
		if (data.TryGetSystemExclusive(out var manufacturer, out var deviceId, out var subId1, out var subId2, out var sysExData))
		{
			// messages read from a file include the terminating end of exclusive byte
			if (manufacturer == WellKnownManufacturers.Universal && sysExData.Span is [] or [0xF7])
			{
				if (subId1 == 0x09 && subId2 == 0x01)
				{
					@event = new SystemOnMessage(deviceId);
					return true;
				}
				else if (subId1 == 0x09 && subId2 == 0x02)
				{
					@event = new SystemOffMessage(deviceId);
					return true;
				}
			}
		}

		@event = null;
		return false;
	}
}

public static partial class MobilePhoneControlMessageExtensions
{
	extension(MidiWriter writer)
	{
		public void WriteGeneralMidiSystemOn(byte deviceId = 0x7F)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Universal, deviceId, 0x09, 0x01, []);
		}

		public void WriteGeneralMidiSystemOff(byte deviceId = 0x7F)
		{
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.Universal, deviceId, 0x09, 0x02, []);
		}

		public void WriteGeneralMidiMidiMasterTuning(byte deviceId, byte masterTuneLsb, byte masterTuneMsb)
		{
			// device control, master fine tuning
			writer.WriteSystemExclusiveEvent(WellKnownManufacturers.UniversalRealTime, deviceId, 0x04, 0x03, [masterTuneLsb, masterTuneMsb]);
		}
	}
}
