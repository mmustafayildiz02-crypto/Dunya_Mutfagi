using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// "Buz" hedefinin yer tutucu ikonu: kodla üretilen buz küpü (yuvarlatılmış açık mavi kare, ışık çizgisi).
    /// Gerçek ikon çizimi gelince yalnızca bu dosya değişir.
    /// </summary>
    public static class IceIcon
    {
        const int TexSize = 64;
        static Sprite sprite;

        public static Sprite Sprite
        {
            get
            {
                if (sprite != null) return sprite;
                var texture = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false)
                {
                    name = "Tex_IceIcon",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
                Color core = Tile.IceCore;
                Color edge = new Color(0.45f, 0.66f, 0.88f);
                var pixels = new Color32[TexSize * TexSize];
                for (int y = 0; y < TexSize; y++)
                    for (int x = 0; x < TexSize; x++)
                    {
                        var uv = new Vector2((x + 0.5f) / TexSize, (y + 0.5f) / TexSize);
                        var c = uv - new Vector2(0.5f, 0.5f);
                        // Yuvarlatılmış kare: içi açık mavi, kenarı koyu mavi çerçeve
                        var q = new Vector2(Mathf.Abs(c.x), Mathf.Abs(c.y)) - new Vector2(0.32f, 0.32f);
                        float box = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - 0.12f;
                        float a = Mathf.Clamp01(-box * 60f);
                        Color col = Color.Lerp(core, edge, Mathf.Clamp01((box + 0.07f) * 25f));
                        // Sol üstte çapraz ışık çizgisi
                        bool inShine = Mathf.Abs(c.x + c.y - 0.04f) < 0.035f && c.x < -0.02f && c.y > 0.08f;
                        if (inShine) col = Color.white;
                        pixels[y * TexSize + x] = new Color(col.r, col.g, col.b, a);
                    }
                texture.SetPixels32(pixels);
                texture.Apply();
                sprite = Sprite.Create(texture, new Rect(0, 0, TexSize, TexSize), new Vector2(0.5f, 0.5f));
                sprite.name = "Sprite_IceIcon";
                sprite.hideFlags = HideFlags.DontSave;
                return sprite;
            }
        }
    }
}
