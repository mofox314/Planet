using System;
using UnityEngine;
using Random = System.Random;

[RequireComponent(typeof(SpriteRenderer))]
public class StarfieldBackground : MonoBehaviour
{
    private const int TextureSize = 2048;
    private const int StarSpacing = 55;

    [Min(1f)] public float startDistanceMultiplier = 1f;
    [Min(2f)] public float textureRadiusMultiplier = 4.25f;

    private Texture2D texture;
    private Sprite sprite;

    public void Generate(float planetRadius, Camera camera)
    {
        float startRadius = planetRadius * startDistanceMultiplier;
        float textureRadius = Mathf.Max(planetRadius * textureRadiusMultiplier, startRadius + planetRadius);
        CameraController controller = CameraController.instance;
        if (camera != null && controller != null)
        {
            float viewRadius = controller.maxCameraSize * Mathf.Sqrt(1f + camera.aspect * camera.aspect);
            textureRadius = Mathf.Max(textureRadius, controller.maxRadiusCameraPos + viewRadius);
        }

        BakeTexture(startRadius, textureRadius, Guid.NewGuid().GetHashCode());
    }

    private void BakeTexture(float startRadius, float textureRadius, int seed)
    {
        float pixelsPerUnit = TextureSize / (2f * textureRadius);
        float startPixels = startRadius * pixelsPerUnit;
        Random random = new Random(seed);
        Color32[] pixels = new Color32[TextureSize * TextureSize];
        DrawBackdrop(pixels, startPixels);
        DrawStars(pixels, startPixels, random);

        ReleaseTexture();
        texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true);
        texture.name = "Generated Starfield";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;
        texture.SetPixels32(pixels);
        sprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), Vector2.one * 0.5f,
            pixelsPerUnit, 0, SpriteMeshType.FullRect);
        texture.Apply(true, true);
        GetComponent<SpriteRenderer>().sprite = sprite;
    }

    private static void DrawBackdrop(Color32[] pixels, float startRadius)
    {
        float center = TextureSize * 0.5f;
        float innerSquared = startRadius * startRadius;
        float fadeRadius = Mathf.Lerp(startRadius, center, 0.58f);
        float fadeSquared = fadeRadius * fadeRadius;
        for (int y = 0; y < TextureSize; y++)
        {
            float dy = y + 0.5f - center;
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = x + 0.5f - center;
                float squaredRadius = dx * dx + dy * dy;
                if (squaredRadius <= innerSquared) continue;

                float fade = Mathf.InverseLerp(innerSquared, fadeSquared, squaredRadius);
                float opacity = fade * fade * (3f - 2f * fade);
                pixels[y * TextureSize + x] = new Color32(7, 11, 24, (byte)(opacity * 242f));
            }
        }
    }

    private static void DrawStars(Color32[] pixels, float startRadius, Random random)
    {
        float center = TextureSize * 0.5f;
        for (int y = 0; y < TextureSize; y += StarSpacing)
        {
            for (int x = 0; x < TextureSize; x += StarSpacing)
            {
                float starX = x + Mathf.Lerp(5f, StarSpacing - 5f, (float)random.NextDouble());
                float starY = y + Mathf.Lerp(5f, StarSpacing - 5f, (float)random.NextDouble());
                float dx = starX - center;
                float dy = starY - center;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                if (radius < startRadius + 3f || starX >= TextureSize - 2f || starY >= TextureSize - 2f) continue;

                float distance = Mathf.InverseLerp(startRadius, center, radius);
                if (random.NextDouble() > Mathf.Lerp(0.12f, 0.28f, distance)) continue;

                float intensity = Mathf.Pow((float)random.NextDouble(), 2.5f);
                float size = Mathf.Lerp(0.9f, 1.9f, intensity);
                float brightness = Mathf.Lerp(0.36f, 0.98f, intensity);
                Color32 color = Color32.Lerp(new Color32(194, 215, 248, 255), new Color32(255, 238, 209, 255),
                    (float)random.NextDouble());
                int right = Mathf.Min(TextureSize - 1, Mathf.CeilToInt(starX + size));
                int top = Mathf.Min(TextureSize - 1, Mathf.CeilToInt(starY + size));
                for (int py = Mathf.FloorToInt(starY - size); py <= top; py++)
                {
                    for (int px = Mathf.FloorToInt(starX - size); px <= right; px++)
                    {
                        float offsetX = px + 0.5f - starX;
                        float offsetY = py + 0.5f - starY;
                        float falloff = 1f - Mathf.Sqrt(offsetX * offsetX + offsetY * offsetY) / size;
                        if (falloff > 0f) BlendPixel(pixels, px, py, color, brightness * Mathf.Sqrt(falloff));
                    }
                }
            }
        }
    }

    private static void BlendPixel(Color32[] pixels, int x, int y, Color32 color, float opacity)
    {
        int index = y * TextureSize + x;
        Color32 background = pixels[index];
        float backgroundAlpha = background.a / 255f * (1f - opacity);
        float alpha = opacity + backgroundAlpha;
        if (alpha <= 0f) return;

        pixels[index] = new Color32(
            (byte)((color.r * opacity + background.r * backgroundAlpha) / alpha),
            (byte)((color.g * opacity + background.g * backgroundAlpha) / alpha),
            (byte)((color.b * opacity + background.b * backgroundAlpha) / alpha),
            (byte)(alpha * 255f));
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
