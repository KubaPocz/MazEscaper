using Core;

namespace UI
{
    public class PhaseLabelView:LabelView
    {
        public override void Render(GameState state)
        {
            text.text = UiText.PhaseName(state.Phase);
        }
    }
}