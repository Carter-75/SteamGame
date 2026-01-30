using System;
using Microsoft.Xna.Framework;

namespace SteamGame.Rendering;

public enum ZoneId
{
    DormantMorning,
    ActiveMidday,
    CollapseEvening,
    FinalNight
}

public readonly record struct ZonePalette(
    Color Background,
    Color Foreground,
    Color Light,
    Color Accent
);

public static class ZonePalettes
{
    public static ZonePalette Get(ZoneId zone) => zone switch
    {
        ZoneId.DormantMorning => new ZonePalette(
            FromHex("0E1621"),
            FromHex("0A0A0A"),
            FromHex("9FB6D9"),
            FromHex("9FB6D9")),
        ZoneId.ActiveMidday => new ZonePalette(
            FromHex("1C2430"),
            FromHex("0A0A0A"),
            FromHex("E8EDF3"),
            FromHex("FFCC00")),
        ZoneId.CollapseEvening => new ZonePalette(
            FromHex("2B1B14"),
            FromHex("090909"),
            FromHex("FF4B2B"),
            FromHex("FF4B2B")),
        ZoneId.FinalNight => new ZonePalette(
            FromHex("05070B"),
            FromHex("0A0A0A"),
            FromHex("5FA3FF"),
            FromHex("FFFFFF")),
        _ => new ZonePalette(Color.Black, Color.Black, Color.White, Color.White)
    };

    private static Color FromHex(string hex)
    {
        if (hex.StartsWith('#'))
        {
            hex = hex[1..];
        }

        byte r = Convert.ToByte(hex[..2], 16);
        byte g = Convert.ToByte(hex.Substring(2, 2), 16);
        byte b = Convert.ToByte(hex.Substring(4, 2), 16);
        return new Color(r, g, b);
    }
}
