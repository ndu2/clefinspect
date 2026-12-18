using System.ComponentModel;
using System.Globalization;

namespace ndu.ClefInspect.Model
{
    /// <summary>
    /// Platform-neutral ARGB color used by the model and view-model layers in place of
    /// <c>System.Windows.Media.Brush</c>/<c>Color</c>. The UI layer converts this to its own
    /// brush type. <see cref="ToString"/> emits the WPF-compatible <c>#AARRGGBB</c> form so that
    /// existing <c>ClefInspect.defaults.json</c> pin-preset colors round-trip unchanged.
    /// </summary>
    [TypeConverter(typeof(ClefColorTypeConverter))]
    public readonly struct ClefColor : IEquatable<ClefColor>
    {
        public byte A { get; }
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }

        public ClefColor(byte a, byte r, byte g, byte b)
        {
            A = a; R = r; G = g; B = b;
        }

        // Neutral stand-ins for the WPF SystemColors the model used as defaults.
        public static ClefColor WindowText => new(0xFF, 0x00, 0x00, 0x00);
        public static ClefColor GrayText => new(0xFF, 0x80, 0x80, 0x80);
        public static ClefColor Window => new(0xFF, 0xFF, 0xFF, 0xFF);
        public static ClefColor SafetyOrange => new(0xFF, 0xFF, 0x6F, 0x00);
        public static ClefColor Yellow => new(0xFF, 0xFF, 0xFF, 0x00);
        public static ClefColor LightSkyBlue => new(0xFF, 0x87, 0xCE, 0xFA);

        /// <summary>
        /// Parses hex (<c>#RGB</c>, <c>#ARGB</c>, <c>#RRGGBB</c>, <c>#AARRGGBB</c>) or a known
        /// color name (e.g. <c>Red</c>), matching what WPF's ColorConverter accepted in configs.
        /// </summary>
        public static bool TryParse(string? s, out ClefColor color)
        {
            color = default;
            if (string.IsNullOrWhiteSpace(s))
            {
                return false;
            }
            s = s.Trim();
            if (s[0] == '#')
            {
                return TryParseHex(s.AsSpan(1), out color);
            }
            // Named color via System.Drawing.Primitives (cross-platform, pure-managed lookup).
            System.Drawing.Color named = System.Drawing.Color.FromName(s);
            if (named.IsKnownColor)
            {
                color = new ClefColor(named.A, named.R, named.G, named.B);
                return true;
            }
            return false;
        }

        public static ClefColor Parse(string? s)
            => TryParse(s, out ClefColor c) ? c : GrayText;

        private static bool TryParseHex(ReadOnlySpan<char> hex, out ClefColor color)
        {
            color = default;
            uint v;
            switch (hex.Length)
            {
                case 3: // RGB
                    if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
                    color = new ClefColor(0xFF,
                        (byte)(((v >> 8) & 0xF) * 0x11), (byte)(((v >> 4) & 0xF) * 0x11), (byte)((v & 0xF) * 0x11));
                    return true;
                case 4: // ARGB
                    if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
                    color = new ClefColor((byte)(((v >> 12) & 0xF) * 0x11),
                        (byte)(((v >> 8) & 0xF) * 0x11), (byte)(((v >> 4) & 0xF) * 0x11), (byte)((v & 0xF) * 0x11));
                    return true;
                case 6: // RRGGBB
                    if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
                    color = new ClefColor(0xFF, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
                    return true;
                case 8: // AARRGGBB
                    if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
                    color = new ClefColor((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v);
                    return true;
                default:
                    return false;
            }
        }

        public override string ToString()
            => $"#{A:X2}{R:X2}{G:X2}{B:X2}";

        public bool Equals(ClefColor other)
            => A == other.A && R == other.R && G == other.G && B == other.B;

        public override bool Equals(object? obj) => obj is ClefColor o && Equals(o);

        public override int GetHashCode() => HashCode.Combine(A, R, G, B);

        public static bool operator ==(ClefColor a, ClefColor b) => a.Equals(b);
        public static bool operator !=(ClefColor a, ClefColor b) => !a.Equals(b);
    }

    /// <summary>
    /// Microsoft.Extensions.Configuration binding for color strings (e.g. <c>"#4DA84D"</c>) to <see cref="ClefColor"/>
    /// </summary>
    public sealed class ClefColorTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => value is string s ? ClefColor.Parse(s) : base.ConvertFrom(context, culture, value);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => destinationType == typeof(string) && value is ClefColor c ? c.ToString() : base.ConvertTo(context, culture, value, destinationType);
    }
}
