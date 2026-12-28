using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: wygląd powierzchni z planszy (zaokrąglone rogi, cienka obwódka). Dwa sprite'y 9-slice z Resources/Skin:
    /// Flat (jednolity, zaokrąglony) i Surface (wnętrze w odcieniu InteriorShade, brzeg jasny), więc jedna barwa
    /// daje i wnętrze, i obwódkę. Skala (pixelsPerUnitMultiplier) ustala promień rogu: większa = mniejszy promień.
    /// Używane przez kod widoków (elementy tworzone w biegu) i przez skrypt skórki sceny.
    /// </summary>
    public static class UiSkin
    {
        public const string FlatPath = "Skin/Flat";
        public const string SurfacePath = "Skin/Surface";

        // Tekstura 48 px, promień rogu 16 px, obwódka 2 px; wnętrze Surface = brzeg * InteriorShade.
        public const int TextureSize = 48;
        public const int CornerRadius = 16;
        public const int BorderWidth = 2;
        public const float InteriorShade = 0.69f;

        // Promień rogu w jednostkach płótna 1920x1080 (plansza 1440x900 * 1.25): panel 10, wiersz 7.5, okno 15.
        public const float PanelScale = 1.6f;
        public const float RowScale = 2.13f;
        public const float DialogScale = 1.07f;
        public const float PillScale = 4f;

        private static Sprite flat;
        private static Sprite surface;

        public static Sprite Flat
        {
            get
            {
                if (flat == null)
                    flat = Resources.Load<Sprite>(FlatPath);
                return flat;
            }
        }

        public static Sprite Surface
        {
            get
            {
                if (surface == null)
                    surface = Resources.Load<Sprite>(SurfacePath);
                return surface;
            }
        }

        // Kolor wnętrza powierzchni z obwódką o danym kolorze (do porównań i dobierania barw).
        public static Color InteriorOf(Color border)
        {
            return new Color(border.r * InteriorShade, border.g * InteriorShade, border.b * InteriorShade, border.a);
        }

        public static void PaintFlat(Image image, Color color, float scale)
        {
            Paint(image, Flat, color, scale);
        }

        public static void PaintSurface(Image image, Color border, float scale)
        {
            Paint(image, Surface, border, scale);
        }

        // Kafelek z obwódką w dowolnym kolorze i osobnym wnętrzem: fill leży nad border, mniejszy o grubość obwódki.
        public static void PaintOutlined(Image border, Image fill, Color borderColor, Color fillColor, float scale)
        {
            PaintFlat(border, borderColor, scale);
            PaintFlat(fill, fillColor, scale);
        }

        private static void Paint(Image image, Sprite sprite, Color color, float scale)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = scale;
            image.color = color;
        }
    }
}
