using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kropka zdarzenia na drodze ekipy: zielona za ekipą, niebieska tam, gdzie stoi, pusta przed nią.
    /// Zmienia: tylko własne UI. Używane przez: ExpeditionPinsView.
    /// </summary>
    public class RouteStopView : MonoBehaviour
    {
        [SerializeField] private Image dot;

        public void Show(ExpeditionStopState state)
        {
            dot.color = state == ExpeditionStopState.Done ? UiColors.StepDone
                : state == ExpeditionStopState.Waiting ? UiColors.StepWaiting : UiColors.Panel;
        }
    }
}
