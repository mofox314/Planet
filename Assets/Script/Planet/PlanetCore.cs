using UnityEngine;
using Random = System.Random;

[RequireComponent(typeof(SpriteRenderer))]
public class PlanetCore : MonoBehaviour
{
    private const int TextureSize = 512;
    private const int BlockCount = 160;
    private const int RockLayerStart = 452;
    private const int RockDetailCount = 56;
    private static readonly Color32 BaseColor = new Color32(180, 89, 66, 255);

    private static readonly Color32[][] LayerColors =
    {
        new[] { new Color32(244, 177, 92, 255), new Color32(252, 199, 108, 255), new Color32(255, 211, 127, 255) },
        new[] { new Color32(218, 111, 61, 255), new Color32(231, 128, 66, 255), new Color32(242, 146, 72, 255) },
        new[] { new Color32(168, 64, 53, 255), new Color32(185, 76, 55, 255), new Color32(201, 87, 58, 255) },
        new[] { new Color32(115, 43, 49, 255), new Color32(133, 50, 50, 255), new Color32(149, 56, 51, 255) },
        new[] { new Color32(64, 33, 44, 255), new Color32(79, 36, 46, 255), new Color32(92, 39, 48, 255) }
    };

    // Grays and cumulative percentages from the visible pixels of Stone.png.
    private static readonly Color32[] RockColors =
    {
        new Color32(51, 51, 51, 255), new Color32(79, 79, 79, 255), new Color32(99, 99, 99, 255),
        new Color32(112, 112, 112, 255), new Color32(127, 127, 127, 255), new Color32(153, 153, 153, 255)
    };
    private static readonly int[] RockColorThresholds = { 4, 9, 19, 29, 83, 100 };

    [Range(0.1f, 1f)] public float radiusRatio = 1f;

    private Texture2D texture;
    private Sprite sprite;

    public void Generate(float innerRadius, int seed)
    {
        if (innerRadius <= 0f) return;

        float radius = innerRadius * radiusRatio;
        ReleaseTexture();
        texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.name = "Generated Planet Core";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(BuildSquarePattern(seed));
        sprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), Vector2.one * 0.5f,
            TextureSize / (radius * 2f), 0, SpriteMeshType.FullRect);
        texture.Apply(false, true);
        GetComponent<SpriteRenderer>().sprite = sprite;
    }

    private static Color32[] BuildSquarePattern(int seed)
    {
        Random random = new Random(seed);
        Random colorRandom = new Random(~seed);
        Color32[] square = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            int layer = y * LayerColors.Length / TextureSize;
            Color32 color = Color32.Lerp(LayerColors[layer][1], BaseColor, 0.12f);
            PaintBlock(square, 0, TextureSize, y, y + 1, color);
        }

        for (int i = 0; i < BlockCount; i++)
        {
            int width = random.Next(64, 122);
            int height = random.Next(24, 53);
            int left = random.Next(TextureSize);
            int centerY = random.Next(TextureSize);
            int bottom = centerY - height / 2;
            int top = Mathf.Min(TextureSize, bottom + height);
            float radius = (centerY + 0.5f) / TextureSize;
            PaintBlock(square, left, width, Mathf.Max(0, bottom), top, PickColor(radius, random, colorRandom));
        }

        PaintRockLayer(square, colorRandom);
        return square;
    }

    private static void PaintRockLayer(Color32[] square, Random random)
    {
        int start = random.Next(TextureSize);
        for (int offset = 0; offset < TextureSize;)
        {
            int width = Mathf.Min(random.Next(14, 31), TextureSize - offset);
            int bottom = RockLayerStart - random.Next(0, 35);
            PaintBlock(square, start + offset, width, bottom, TextureSize, PickRockColor(random));
            offset += width;
        }

        for (int i = 0; i < RockDetailCount; i++)
        {
            int left = random.Next(TextureSize);
            int width = random.Next(5, 13);
            int bottom = random.Next(RockLayerStart, TextureSize);
            int top = Mathf.Min(TextureSize, bottom + random.Next(12, 30));
            PaintBlock(square, left, width, bottom, top, PickRockColor(random));
        }
    }

    private static Color32 PickRockColor(Random random)
    {
        int roll = random.Next(100);
        int index = 0;
        while (roll >= RockColorThresholds[index]) index++;
        return RockColors[index];
    }

    private static Color32 PickColor(float radius, Random random, Random colorRandom)
    {
        int swatch = random.Next(LayerColors[0].Length);
        int lastLayer = LayerColors.Length - 1;
        float layerPosition = radius * LayerColors.Length;
        int layer = (int)layerPosition;
        float palettePosition = Mathf.Clamp(layerPosition - 0.5f, 0f, lastLayer);
        int lowerLayer = (int)palettePosition;
        int upperLayer = Mathf.Min(lowerLayer + 1, lastLayer);
        Color32 blendedColor = Color32.Lerp(LayerColors[lowerLayer][swatch], LayerColors[upperLayer][swatch],
            palettePosition - lowerLayer);
        Color32 color = Color32.Lerp(LayerColors[layer][swatch], blendedColor, 0.4f);
        color = Color32.Lerp(color, BaseColor, 0.12f);
        int shade = colorRandom.Next(-12, 13);
        int tint = colorRandom.Next(-8, 9);
        color.r = (byte)Mathf.Clamp(color.r + shade + tint, 0, 255);
        color.g = (byte)Mathf.Clamp(color.g + shade + colorRandom.Next(-4, 5), 0, 255);
        color.b = (byte)Mathf.Clamp(color.b + shade - tint, 0, 255);
        return color;
    }

    private static void PaintBlock(Color32[] pixels, int left, int width, int bottom, int top, Color32 color)
    {
        for (int y = bottom; y < top; y++)
        {
            int rowStart = y * TextureSize;
            // Blocks crossing the edge continue on the other side of the square.
            for (int x = 0; x < width; x++) pixels[rowStart + (left + x) % TextureSize] = color;
        }
    }

    private void OnDestroy()
    {
        ReleaseTexture();
    }

    private void ReleaseTexture()
    {
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
