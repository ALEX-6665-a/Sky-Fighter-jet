using UnityEngine;

namespace KongTian
{
    /// <summary>占位图形工厂：纯代码生成 Sprite（D11）。M4 升级为带细节的造型 + 星空背景。</summary>
    public static class ShapeFactory
    {
        private static Sprite _player, _enemy, _bullet, _square, _starfield, _glow;

        public static Sprite Player    => _player    ??= MakeJet(Color.cyan, new Color(0.2f, 0.6f, 1f));
        public static Sprite Enemy     => _enemy     ??= MakeDiamond(Color.white);
        public static Sprite Bullet    => _bullet    ??= MakeCapsule(Color.yellow);
        public static Sprite Square    => _square    ??= MakeSquare(Color.white);
        public static Sprite Starfield => _starfield ??= MakeStarfield();
        public static Sprite Glow      => _glow      ??= MakeGlow();
        private static Sprite _missile, _blast;
        public static Sprite Missile => _missile ??= MakeMissile();
        public static Sprite Blast => _blast ??= MakeBlast();

        private static Sprite MakeMissile()
        {
            var tex = new Texture2D(32, 96, TextureFormat.RGBA32, false);
            for (int y = 0; y < 96; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Mathf.Abs(x - 15.5f);
                Color color = Color.clear;
                if (y < 36 && d < y * .21f) color = new Color(1, .5f, .07f, y / 35f);
                if (y >= 32 && y < 54 && d < (54 - y) * .74f) color = new Color(1, .34f, .08f);
                if (y >= 34 && d < Mathf.Min(7, (96 - y) * .4f))
                    color = y > 75 || y < 42 ? new Color(1, .36f, .12f) : Color.white;
                tex.SetPixel(x, y, color);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 96), Vector2.one * .5f, 80);
        }

        private static Sprite MakeBlast()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x - 127.5f, y - 127.5f).magnitude / 128f;
                float edge = Mathf.Clamp01(1 - Mathf.Abs(r - .975f) * 40);
                float core = Mathf.Clamp01(1 - r);
                tex.SetPixel(x, y, new Color(1, .44f + .4f * edge, .1f, edge + core * core * .8f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * .5f, size);
        }

        /// <summary>战斗机：主机身 + 两侧机翼 + 尾部，机头朝 +Y。</summary>
        private static Sprite MakeJet(Color body, Color wing)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var px = new Color[s * s];
            int cx = s / 2;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int dy = y - cx; // -32..31
                int dx = x - cx;
                Color c = Color.clear;
                // 主机身：细长三角，机头在上
                if (dy >= -20 && dy <= 30 && Mathf.Abs(dx) <= Mathf.Lerp(9f, 1f, (dy + 20) / 50f))
                    c = body;
                // 机翼：后半段向两侧展开
                if (dy >= -14 && dy <= 2 && Mathf.Abs(dx) <= Mathf.Lerp(4f, 28f, (2 - dy) / 16f) && Mathf.Abs(dx) > 6)
                    c = wing;
                // 尾焰口深色
                if (dy >= -22 && dy <= -18 && Mathf.Abs(dx) <= 5)
                    c = new Color(0.15f, 0.15f, 0.2f);
                px[y * s + x] = c;
            }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        /// <summary>菱形敌人（白色，实际颜色由 SpriteRenderer.color 按类型着色）。</summary>
        private static Sprite MakeDiamond(Color color)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var px = new Color[s * s];
            int cx = s / 2;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int d = Mathf.Abs(x - cx) + Mathf.Abs(y - cx);
                px[y * s + x] = d <= cx - 2 ? color : Color.clear;
            }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite MakeCapsule(Color color)
        {
            const int w = 16, h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float edge = Mathf.Min(x, w - 1 - x) / (w * 0.5f);
                px[y * w + x] = new Color(color.r, color.g, color.b, edge);
            }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h / 1.2f);
        }

        private static Sprite MakeSquare(Color color)
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var px = new Color[8 * 8];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8);
        }

        /// <summary>径向渐变光晕，用于尾焰/爆闪。</summary>
        private static Sprite MakeGlow()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d));
            }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        /// <summary>星空背景：深色 + 随机星点，可平铺。</summary>
        private static Sprite MakeStarfield()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color[s * s];
            Random.State old = Random.state;
            Random.InitState(12345); // 固定种子，每次一致
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color(0.04f, 0.07f, 0.13f, 1f);
            for (int i = 0; i < 220; i++)
            {
                int x = Random.Range(0, s), y = Random.Range(0, s);
                float b = Random.Range(0.3f, 1f);
                float size = Random.value > 0.92f ? 2 : 1;
                for (int yy = 0; yy < size; yy++)
                for (int xx = 0; xx < size; xx++)
                {
                    int idx = ((y + yy) % s) * s + ((x + xx) % s);
                    px[idx] = new Color(b, b, b * 1.1f, 1f);
                }
            }
            Random.state = old;
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }
    }
}
