using UnityEngine;

public static class GardenPalette
{
    // Night-sky storybook palette, stored here so every scene tint has a named role.
    public static readonly Color NightSky = Hex("22294A");
    public static readonly Color Moon = Hex("FFE3AF");
    public static readonly Color Star = Hex("FFF0C1");
    public static readonly Color FarHillBlue = Hex("303D58");
    public static readonly Color FarHillGreen = Hex("304A52");
    public static readonly Color Grass = Hex("3C594B");
    public static readonly Color Path = Hex("887061");
    public static readonly Color PathEdge = Hex("B99172");
    public static readonly Color House = Hex("5C4A5C");
    public static readonly Color Roof = Hex("8C5965");
    public static readonly Color Window = Hex("FFD071");
    public static readonly Color WindowFrame = Hex("7A5657");
    public static readonly Color Pot = Hex("A86458");
    public static readonly Color PotRim = Hex("D28B70");
    public static readonly Color Stem = Hex("67A675");
    public static readonly Color Leaf = Hex("7DB87D");
    public static readonly Color LeafLight = Hex("8FC890");
    public static readonly Color Rose = Hex("FFAFA2");
    public static readonly Color Butter = Hex("FFD48A");
    public static readonly Color Lavender = Hex("C3B7FA");
    public static readonly Color Mint = Hex("A9DFC0");
    public static readonly Color FlowerHeart = Hex("FFD56F");
    public static readonly Color Pond = Hex("6BB7C1");
    public static readonly Color PondShimmer = Hex("D4EFE0");
    public static readonly Color Water = Hex("90D4CF");
    public static readonly Color WaterDrop = Hex("B3E8EA");
    public static readonly Color Can = Hex("D1AD88");
    public static readonly Color CanRim = Hex("E9C394");
    public static readonly Color UiPanel = Hex("1A2436");
    public static readonly Color UiText = Hex("F4E8D0");
    public static readonly Color UiSoft = Hex("D6DECF");
    public static readonly Color UiInactive = Hex("6B7D72");
    public static readonly Color UiBar = Hex("424F5C");
    public static readonly Color PondLabel = Hex("20343D");
    public static readonly Color WindowWood = Hex("7A5657");

    static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value, out Color color);
        return color;
    }
}
