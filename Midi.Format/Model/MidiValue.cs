using System.Runtime.CompilerServices;
using System.Text;

namespace Midi.Format.Model;

/// <summary>
/// Converts values of the model to their MIDI representation, and rejects values which can not be represented.
/// </summary>
internal static class MidiValue
{
	// every byte maps to a character, so text in any single byte encoding is preserved
	private static readonly Encoding TextEncoding = Encoding.GetEncoding(
		Encoding.Latin1.CodePage,
		EncoderFallback.ExceptionFallback,
		DecoderFallback.ExceptionFallback
	);

	/// <summary>
	/// Converts a channel (1-16) to its zero based representation.
	/// </summary>
	public static byte ToChannelNumber(int channel, [CallerArgumentExpression(nameof(channel))] string? name = null) => channel switch
	{
		>= 1 and <= 16 => (byte)(channel - 1),
		_ => throw new ArgumentOutOfRangeException(name, channel, "Channel must be in range 1..16."),
	};

	public static byte ToDataByte(int value, [CallerArgumentExpression(nameof(value))] string? name = null) => value switch
	{
		>= 0 and <= 0x7F => (byte)value,
		_ => throw new ArgumentOutOfRangeException(name, value, "Value must be in range 0..127."),
	};

	public static byte[] GetBytes(string text) => TextEncoding.GetBytes(text);

	public static string GetString(ReadOnlySpan<byte> bytes) => TextEncoding.GetString(bytes);
}
