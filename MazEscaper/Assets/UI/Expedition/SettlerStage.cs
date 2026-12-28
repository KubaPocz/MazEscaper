using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: osadnicy w osadzie 3D widziani od strony interfejsu: gdzie na ekranie jest głowa danej osoby.
    /// Klasa pochodna: World.SettlersView. Używane przez: StartScreenView.
    /// </summary>
    public abstract class SettlerStage : GameView
    {
        /// <summary>Punkt ekranu na głowie osoby; null, gdy jej tam nie ma.</summary>
        public abstract Vector2? HeadPoint(int residentId);
    }
}
