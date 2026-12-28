using System.Collections.Generic;
using UnityEngine;

namespace RollerDerby
{
    /// <summary>Creates compact, stylized card portraits at runtime so every JSON player has unique card art.</summary>
    public static class PlayerCardArtFactory
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite GetPortrait(DerbyPlayerData player, DerbyTeamData team)
        {
            if (player == null) return null;
            if (cache.TryGetValue(player.id, out Sprite existing) && existing != null) return existing;

            Color teamColor = new Color(0.10f, 0.63f, 0.75f, 1f);
            if (team != null && ColorUtility.TryParseHtmlString(team.primaryColor, out Color parsed)) teamColor = parsed;
            Sprite sprite = BuildPortrait(player.portraitSeed, teamColor);
            cache[player.id] = sprite;
            return sprite;
        }

        private static Sprite BuildPortrait(int seed, Color primary)
        {
            const int width = 128;
            const int height = 156;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color dark = new Color(0.035f, 0.055f, 0.09f, 1f);
            Color secondary = Color.Lerp(primary, Color.white, 0.32f);
            Color skin = new Color(0.76f, 0.52f, 0.38f, 1f);
            Color[] skins = {
                new Color(0.94f, 0.72f, 0.57f), new Color(0.72f, 0.46f, 0.32f),
                new Color(0.56f, 0.35f, 0.25f), new Color(0.86f, 0.63f, 0.46f),
                new Color(0.67f, 0.49f, 0.39f)
            };
            skin = skins[Mathf.Abs(seed) % skins.Length];
            Color helmet = Color.Lerp(secondary, Color.black, 0.22f + (Mathf.Abs(seed / 7) % 4) * 0.07f);
            Color hair = new Color(0.09f + (Mathf.Abs(seed) % 6) * 0.07f, 0.07f, 0.07f, 1f);

            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                Color bg = Color.Lerp(dark, Color.Lerp(primary, dark, 0.55f), t * 0.58f);
                for (int x = 0; x < width; x++) texture.SetPixel(x, y, bg);
            }

            // Background diagonal light bars.
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (((x + y + Mathf.Abs(seed % 20)) % 39) < 4 && y > 30)
                {
                    Color c = texture.GetPixel(x, y);
                    texture.SetPixel(x, y, Color.Lerp(c, secondary, 0.22f));
                }
            }

            DrawEllipse(texture, 16, 4, 112, 54, dark); // lower shadow/skate base
            DrawRect(texture, 18, 20, 110, 90, primary); // torso
            DrawEllipse(texture, 26, 68, 102, 136, skin); // face/head
            DrawEllipse(texture, 22, 91, 106, 151, helmet); // helmet cap
            DrawRect(texture, 21, 113, 107, 124, helmet);
            DrawRect(texture, 22, 96, 106, 101, secondary); // helmet stripe
            DrawRect(texture, 33, 82, 48, 88, dark); // left eye
            DrawRect(texture, 80, 82, 95, 88, dark); // right eye
            DrawRect(texture, 51, 67, 76, 71, new Color(0.45f, 0.22f, 0.19f)); // mouth
            DrawRect(texture, 24, 37, 104, 44, secondary); // jersey number strip
            DrawEllipse(texture, 36, 2, 62, 19, dark); // skate wheels/foot details
            DrawEllipse(texture, 67, 2, 94, 19, dark);

            // Distinct helmet accents and jersey markings.
            int stripe = 8 + Mathf.Abs(seed % 5) * 3;
            DrawRect(texture, stripe, 139, stripe + 11, 151, secondary);
            DrawRect(texture, 108 - stripe, 139, 119 - stripe, 151, secondary);
            DrawRect(texture, 53, 25, 75, 32, dark);

            texture.Apply(false, true);
            Sprite result = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            result.name = "PlayerCardPortrait_" + seed;
            return result;
        }

        private static void DrawRect(Texture2D texture, int xMin, int yMin, int xMax, int yMax, Color color)
        {
            for (int y = Mathf.Max(0, yMin); y < Mathf.Min(texture.height, yMax); y++)
            for (int x = Mathf.Max(0, xMin); x < Mathf.Min(texture.width, xMax); x++) texture.SetPixel(x, y, color);
        }

        private static void DrawEllipse(Texture2D texture, int xMin, int yMin, int xMax, int yMax, Color color)
        {
            float cx = (xMin + xMax) * 0.5f;
            float cy = (yMin + yMax) * 0.5f;
            float rx = Mathf.Max(1f, (xMax - xMin) * 0.5f);
            float ry = Mathf.Max(1f, (yMax - yMin) * 0.5f);
            for (int y = Mathf.Max(0, yMin); y < Mathf.Min(texture.height, yMax); y++)
            for (int x = Mathf.Max(0, xMin); x < Mathf.Min(texture.width, xMax); x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                if (dx * dx + dy * dy <= 1f) texture.SetPixel(x, y, color);
            }
        }
    }
}
