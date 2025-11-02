using Midi.Format.LowLevel;
using Midi.Format.Model;
using System.Diagnostics.CodeAnalysis;

namespace Midi.Format.Extensions;

public static partial class WellKnownManufacturers
{
	public const byte Universal = 0x7E;
}

public interface ISystemMessageParser
{
	static abstract bool TryParse(MidiEventData data, [NotNullWhen(true)] out MidiEvent? @event);
}