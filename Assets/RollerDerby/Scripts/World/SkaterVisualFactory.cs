using UnityEngine;

namespace RollerDerby
{
    public static class SkaterVisualFactory
    {
        private static Sprite blockerSprite;
        private static Sprite jammerSprite;

        public static Sprite GetSprite(bool jammer)
        {
            if (jammer)
            {
                if (jammerSprite == null) jammerSprite = BuildSprite(true);
                return jammerSprite;
            }
            if (blockerSprite == null) blockerSprite = BuildSprite(false);
            return blockerSprite;
        }

        private static Sprite BuildSprite(bool isJammer)
        {
            const int size = 96;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color outline = new Color(0.035f, 0.045f, 0.065f, 1f);
            Color fill = Color.white;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float angle = Mathf.Atan2(p.y, p.x);
                    float radius = p.magnitude;
                    float outerRadius = isJammer ? 38f + 4f * Mathf.Cos(angle * 5f) : 39f;
                    Color c = new Color(0f, 0f, 0f, 0f);
                    if (radius <= outerRadius)
                        c = radius >= outerRadius - 5f ? outline : fill;

                    // Forward-facing white stripe; gives the token an obvious direction of travel.
                    if (p.x > 7f && p.x < 28f && Mathf.Abs(p.y) < (isJammer ? 4.5f : 3.5f) && radius < outerRadius - 6f)
                        c = new Color(1f, 1f, 1f, 1f);

                    // Small skate marks beneath the body.
                    if (p.x < -8f && p.x > -24f && Mathf.Abs(Mathf.Abs(p.y) - 13f) < 2.5f && radius < outerRadius - 3f)
                        c = outline;

                    texture.SetPixel(x, y, c);
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
        }
    }
}
