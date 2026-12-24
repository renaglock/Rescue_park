using UnityEngine;

namespace RescueRanch.View
{
    /// Los tiempos, alturas y velocidades de lo que se siente al jugar, para ajustarlos en el Inspector sin tocar código
    /// (Datos/Sensaciones.asset). Las distancias van en casillas: 1/16 es un píxel.
    [CreateAssetMenu(menuName = "Rescue Ranch/Sensaciones", fileName = "Sensaciones")]
    public sealed class FeelSettings : ScriptableObject
    {
        [Header("Jugador")]
        [Tooltip("Casillas por segundo")]
        public float walkSpeed = 4f;
        [Tooltip("Cada cuántos segundos caminando sale una nube de polvo")]
        public float dustEvery = 0.22f;
        [Tooltip("Cuánto dura una nube de polvo")]
        public float dustSeconds = 0.3f;
        [Tooltip("Cada cuántos segundos caminando suena un paso")]
        public float stepEvery = 0.3f;

        [Tooltip("Cada cuántas casillas queda una huella en la nieve")]
        public float footprintStride = 0.375f;
        [Tooltip("Cuánto dura una huella")]
        public float footprintSeconds = 9f;

        [Header("Primer día")]
        [Tooltip("Cuánto sube y baja la flecha que guía")]
        public float arrowBob = 2f / 16f;
        [Tooltip("Qué tan rápido se mueve la flecha")]
        public float arrowSpeed = 6f;
        [Tooltip("Casillas por segundo de Rosa al ir de un lugar a otro")]
        public float rosaSpeed = 3f;
        [Tooltip("Segundos entre una cosa que dice Rosa y la siguiente")]
        public float rosaPause = 2.5f;

        [Header("Bosque")]
        [Tooltip("Cuánto se ve un árbol que tapa al jugador o algo que se usa (0 = nada)")]
        [Range(0f, 1f)] public float treeFadeAlpha = 0.35f;
        [Tooltip("Cuánto demora en ponerse transparente")]
        public float treeFadeSeconds = 0.15f;

        [Header("Cámara")]
        [Tooltip("Qué tan rápido alcanza al jugador; 0 = pegada")]
        public float cameraSmooth = 0.12f;

        [Header("Animales")]
        [Tooltip("Casillas por segundo al pasear")]
        public float wanderSpeed = 1.2f;
        [Tooltip("Pausa entre paseos, de mínimo a máximo, en segundos")]
        public Vector2 wanderPause = new Vector2(1.5f, 4f);
        [Tooltip("Probabilidad de ponerse a comer en vez de pasear")]
        [Range(0f, 1f)] public float eatChance = 0.3f;
        public float eatSeconds = 2f;
        [Tooltip("Altura del salto del conejo al pasear")]
        public float hopHeight = 2f / 16f;
        [Tooltip("Cuánto dura el corazón o la nota al cuidarlo")]
        public float reactionSeconds = 1.2f;
        [Tooltip("Cuánto sube el corazón o la nota")]
        public float reactionRise = 0.75f;

        [Header("Visitantes")]
        [Tooltip("Altura del rebote al caminar")]
        public float bobHeight = 1f / 16f;
        [Tooltip("Rebotes por segundo")]
        public float bobSpeed = 5f;
        [Tooltip("Cuánto se ve la burbuja con lo que les gustó o les faltó")]
        public float likeSeconds = 2.5f;

        [Header("Modo edición")]
        [Tooltip("Cuánto dura el rebote del objeto recién puesto")]
        public float placeBounceSeconds = 0.15f;
        [Tooltip("Cuánto se estira y se aplasta (0,2 = 20 %)")]
        public float placeStretch = 0.2f;
    }
}
