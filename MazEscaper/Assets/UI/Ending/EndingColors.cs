using UnityEngine;

namespace UI
{
    /// <summary>Rola: kolor dla znaczenia na ekranie końca. Używane przez: EndingView, TimelineMarkView, EpilogueCardView.</summary>
    public static class EndingColors
    {
        public static Color Of(EndingTone tone)
        {
            switch (tone)
            {
                case EndingTone.Warning: return UiColors.Warning;
                case EndingTone.Goal: return UiColors.Primary;
                case EndingTone.Danger: return UiColors.Danger;
                case EndingTone.Good: return UiColors.Good;
                default: return UiColors.TextSoft;
            }
        }
    }
}
