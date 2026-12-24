using System;

namespace RescueRanch.Missions
{
    /// Un animal que espera ayuda en el bosque o la selva: de una misión o de los rescates del día. Los del día se guardan con
    /// la partida; los de las misiones salen de MissionSystem. Campos públicos para que JsonUtility los serialice.
    [Serializable]
    public class RescueSite
    {
        public string speciesId;
        public RescueType type;
        /// Cuántas veces hay que ayudar: soltar la red una vez, o recoger cada basura o mover cada rama.
        public int goal = 1;
        public int progress;
        public bool done;
        /// 0 = rescate del día; si no, el número de la misión.
        public int mission;
        /// El jugador ya lo vio en esta visita (no se guarda).
        [NonSerialized] public bool found;

        public int Left => goal - progress;
    }
}
