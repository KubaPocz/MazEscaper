using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: ekipa w labiryncie 3D widziana od strony interfejsu: czy już doszła i gdzie na ekranie są jej ludzie i droga.
    /// Dzięki niej okno decyzji i tabliczki nie muszą znać warstwy 3D.
    /// Klasa pochodna: World.ExpeditionCrewView. Używane przez: ExpeditionDecisionView, ExpeditionPinsView.
    /// </summary>
    public abstract class CrewStage : GameView
    {
        /// <summary>Ekipa jest w labiryncie.</summary>
        public abstract bool IsOut { get; }

        /// <summary>Ekipa doszła do swojego miejsca. Marsz trwa parę sekund i niczego w grze nie wstrzymuje.</summary>
        public abstract bool HasArrived { get; }

        /// <summary>Gdzie na drodze jest teraz ekipa (miara: ExpeditionStop.Part).</summary>
        public abstract float ShownPart { get; }

        /// <summary>Punkt ekranu nad środkiem ekipy.</summary>
        public abstract Vector2 CrewPoint { get; }

        /// <summary>Punkt ekranu nad głową osoby; null, gdy jej tam nie ma.</summary>
        public abstract Vector2? HeadPoint(int residentId);

        /// <summary>Punkt ekranu przy bramie, którą ekipa wychodzi z osady i wraca.</summary>
        public abstract Vector2 GatePoint { get; }

        /// <summary>Punkt ekranu na drodze ekipy.</summary>
        public abstract Vector2 RoutePoint(float part);
    }
}
