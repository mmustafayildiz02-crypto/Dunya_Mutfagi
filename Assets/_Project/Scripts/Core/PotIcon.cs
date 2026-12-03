using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// "Tencere" hedefinin yer tutucu ikonu: kodla üretilen koyu tencere ve üstünde kabaran beyaz köpük.
    /// Gerçek ikon çizimi gelince yalnızca bu dosya değişir.
    /// </summary>
    public static class PotIcon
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
                    name = "Tex_PotIcon",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
                Color body = Tile.PotBody;
                Color foam = Tile.PotFoam;
                var pixels = new Color32[TexSize * TexSize];
                for (int y = 0; y < TexSize; y++)
                    for (int x = 0; x < TexSize; x++)
                    {
                        var c = new Vector2((x + 0.5f) / TexSize - 0.5f, (y + 0.5f) / TexSize - 0.5f);
                        Color col = Color.clear;

                        // Gövde: yuvarlatılmış dikdörtgen, alt yarıda
                        var q = new Vector2(Mathf.Abs(c.x), Mathf.Abs(c.y + 0.12f)) - new Vector2(0.28f, 0.2f);
                        float bodyD = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - 0.06f;
                        // Kulplar
                        bool handle = Mathf.Abs(c.y + 0.02f) < 0.04f && Mathf.Abs(c.x) > 0.3f && Mathf.Abs(c.x) < 0.42f;
                        if (bodyD < 0f || handle) col = body;

                        // Köpük: ağzın üstünde üç daire
                        float foamD = Mathf.Min(
                            (c - new Vector2(-0.16f, 0.17f)).magnitude - 0.13f,
                            Mathf.Min((c - new Vector2(0.02f, 0.22f)).magnitude - 0.16f,
                                      (c - new Vector2(0.19f, 0.16f)).magnitude - 0.12f));
                        if (foamD < 0f) col = foam;

                        pixels[y * TexSize + x] = col;
                    }
                texture.SetPixels32(pixels);
                texture.Apply();
                sprite = Sprite.Create(texture, new Rect(0, 0, TexSize, TexSize), new Vector2(0.5f, 0.5f));
                sprite.name = "Sprite_PotIcon";
                sprite.hideFlags = HideFlags.DontSave;
                return sprite;
            }
        }
    }
}
