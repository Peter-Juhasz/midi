using Midi.Format.LowLevel;
using Midi.Format.Model;
using System.Diagnostics.CodeAnalysis;

namespace Midi.Format.Extensions;

public static partial class WellKnownManufacturers
{
	/// <summary>
	/// Universal non-real time messages.
	/// </summary>
	public const byte Universal = 0x7E;

	/// <summary>
	/// Universal real time messages.
	/// </summary>
	public const byte UniversalRealTime = 0x7F;
}

public interface ISystemMessageParser
{
	static abstract bool TryParse(MidiEventData data, [NotNullWhen(true)] out MidiEvent? @event);
}