using UnityEngine;

namespace Zaliczenie
{
    public static class GameFont
    {
        static Font font;
        static bool tried;

        public static Font Get()
        {
            if (font != null || tried)
                return font;

            tried = true;

            font = Resources.Load<Font>("Fonts/HudFont");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return font;
        }
    }
}
