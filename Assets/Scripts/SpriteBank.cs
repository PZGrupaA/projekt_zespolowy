using System.Collections.Generic;
using UnityEngine;

namespace Zaliczenie
{
    public static class SpriteBank
    {
        static readonly Dictionary<string, Sprite> singles = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite[]> strips = new Dictionary<string, Sprite[]>();
        static readonly Dictionary<char, Sprite> glyphs = new Dictionary<char, Sprite>();
        static Sprite solid;

        public static Sprite LoadSingle(string resourceName)
        {
            if (singles.TryGetValue(resourceName, out Sprite cached))
                return cached;

            Sprite sprite = Resources.Load<Sprite>("Sprites/" + resourceName);
            if (sprite == null)
            {
                Sprite[] all = Resources.LoadAll<Sprite>("Sprites/" + resourceName);
                if (all != null && all.Length > 0)
                    sprite = all[0];
            }

            if (sprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Sprites/" + resourceName);
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 1f);
            }

            singles[resourceName] = sprite;
            return sprite;
        }

        public static Sprite[] SliceHorizontal(string resourceName, int frameWidth, int frameHeight)
        {
            string key = resourceName + ":" + frameWidth + "x" + frameHeight;
            if (strips.TryGetValue(key, out Sprite[] cached))
                return cached;

            Texture2D texture = Resources.Load<Texture2D>("Sprites/" + resourceName);
            if (texture == null || frameWidth <= 0 || frameHeight <= 0)
            {
                strips[key] = new Sprite[0];
                return strips[key];
            }

            if (!texture.isReadable)
            {
                Sprite whole = LoadSingle(resourceName);
                strips[key] = whole != null ? new[] { whole } : new Sprite[0];
                return strips[key];
            }

            int count = Mathf.Max(1, texture.width / frameWidth);
            Sprite[] frames = new Sprite[count];
            float y = Mathf.Max(0f, texture.height - frameHeight);
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(
                    texture,
                    new Rect(i * frameWidth, y, frameWidth, frameHeight),
                    new Vector2(0.5f, 0.5f),
                    1f);
            }

            strips[key] = frames;
            return frames;
        }

        public static Sprite Solid(Color color)
        {
            if (solid != null)
                return solid;

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            solid = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            return solid;
        }

        public static Sprite MakeGlyphSprite(char letter)
        {
            char key = char.ToUpperInvariant(letter);
            if (glyphs.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color ink = Color.white;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, clear);
            }

            DrawGlyph(texture, key, ink);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            glyphs[key] = sprite;
            return sprite;
        }

        static void DrawGlyph(Texture2D texture, char c, Color ink)
        {
            int[,] map = GlyphMap(c);
            if (map == null)
                return;

            int rows = map.GetLength(0);
            int cols = map.GetLength(1);
            int scale = 4;
            int ox = (texture.width - cols * scale) / 2;
            int topPad = (texture.height - rows * scale) / 2;

            for (int r = 0; r < rows; r++)
            {
                for (int col = 0; col < cols; col++)
                {
                    if (map[r, col] == 0)
                        continue;

                    int px = ox + col * scale;
                    int py = texture.height - topPad - (r + 1) * scale;
                    for (int dy = 0; dy < scale; dy++)
                    {
                        for (int dx = 0; dx < scale; dx++)
                        {
                            int x = px + dx;
                            int y = py + dy;
                            if (x >= 0 && y >= 0 && x < texture.width && y < texture.height)
                                texture.SetPixel(x, y, ink);
                        }
                    }
                }
            }
        }

        static int[,] GlyphMap(char c)
        {
            switch (c)
            {
                case 'A': return new[,] { {0,1,1,1,0},{1,0,0,0,1},{1,1,1,1,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1} };
                case 'B': return new[,] { {1,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,0} };
                case 'C': return new[,] { {0,1,1,1,0},{1,0,0,0,1},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,1},{0,1,1,1,0} };
                case 'D': return new[,] { {1,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,0} };
                case 'E': return new[,] { {1,1,1,1,1},{1,0,0,0,0},{1,0,0,0,0},{1,1,1,1,0},{1,0,0,0,0},{1,0,0,0,0},{1,1,1,1,1} };
                case 'F': return new[,] { {1,1,1,1,1},{1,0,0,0,0},{1,0,0,0,0},{1,1,1,1,0},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0} };
                case 'G': return new[,] { {0,1,1,1,0},{1,0,0,0,1},{1,0,0,0,0},{1,0,1,1,1},{1,0,0,0,1},{1,0,0,0,1},{0,1,1,1,0} };
                case 'H': return new[,] { {1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1} };
                case 'I': return new[,] { {1,1,1,1,1},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{1,1,1,1,1} };
                case 'J': return new[,] { {0,0,1,1,1},{0,0,0,1,0},{0,0,0,1,0},{0,0,0,1,0},{1,0,0,1,0},{1,0,0,1,0},{0,1,1,0,0} };
                case 'K': return new[,] { {1,0,0,0,1},{1,0,0,1,0},{1,0,1,0,0},{1,1,0,0,0},{1,0,1,0,0},{1,0,0,1,0},{1,0,0,0,1} };
                case 'L': return new[,] { {1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0},{1,1,1,1,1} };
                case 'M': return new[,] { {1,0,0,0,1},{1,1,0,1,1},{1,0,1,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1} };
                case 'N': return new[,] { {1,0,0,0,1},{1,1,0,0,1},{1,0,1,0,1},{1,0,0,1,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1} };
                case 'O': return new[,] { {0,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{0,1,1,1,0} };
                case 'P': return new[,] { {1,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,0},{1,0,0,0,0},{1,0,0,0,0},{1,0,0,0,0} };
                case 'Q': return new[,] { {0,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,1,0,1},{1,0,0,1,0},{0,1,1,0,1} };
                case 'R': return new[,] { {1,1,1,1,0},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,0},{1,0,1,0,0},{1,0,0,1,0},{1,0,0,0,1} };
                case 'S': return new[,] { {0,1,1,1,0},{1,0,0,0,1},{1,0,0,0,0},{0,1,1,1,0},{0,0,0,0,1},{1,0,0,0,1},{0,1,1,1,0} };
                case 'T': return new[,] { {1,1,1,1,1},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0} };
                case 'U': return new[,] { {1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{0,1,1,1,0} };
                case 'V': return new[,] { {1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{0,1,0,1,0},{0,0,1,0,0} };
                case 'W': return new[,] { {1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,1,0,1},{1,0,1,0,1},{1,1,0,1,1},{1,0,0,0,1} };
                case 'X': return new[,] { {1,0,0,0,1},{1,0,0,0,1},{0,1,0,1,0},{0,0,1,0,0},{0,1,0,1,0},{1,0,0,0,1},{1,0,0,0,1} };
                case 'Y': return new[,] { {1,0,0,0,1},{1,0,0,0,1},{0,1,0,1,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0},{0,0,1,0,0} };
                case 'Z': return new[,] { {1,1,1,1,1},{0,0,0,0,1},{0,0,0,1,0},{0,0,1,0,0},{0,1,0,0,0},{1,0,0,0,0},{1,1,1,1,1} };
                default: return new[,] { {1,1,1,1,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,0,0,0,1},{1,1,1,1,1} };
            }
        }

        public static void AlignSpriteBottom(Transform target, Sprite sprite, float floorY)
        {
            if (target == null || sprite == null)
                return;

            float scaleY = target.lossyScale.y;
            if (scaleY < 0f)
                scaleY = -scaleY;
            if (scaleY < 0.0001f)
                scaleY = 1f;

            float worldBottom = target.position.y + sprite.bounds.min.y * scaleY;
            float delta = floorY - worldBottom;
            if (delta > -0.001f && delta < 0.001f)
                return;

            Vector3 position = target.position;
            position.y += delta;
            target.position = position;
        }
    }
}
