using System;
using System.Collections.Generic;
using System.Linq;

namespace RescueRanch.Missions
{
    /// Avanza las misiones de historia: las abre cuando se cumple su condición y avanza sus pasos (encontrar, liberar y
    /// traer). Publica eventos; los premios los aplica quien escucha MissionCompleted (ver MissionRewards).
    public class MissionSystem
    {
        /// Paso de una misión que todavía no se abre.
        public const int Closed = -1;

        private readonly List<MissionData> _missions;
        // Por misión: Closed, el paso actual o Steps.Count si ya terminó.
        private readonly int[] _steps;
        private readonly int[] _progress;
        private int _level = 1;
        private int _jungleAnimals;

        public MissionSystem(IEnumerable<MissionData> missions)
        {
            if (missions == null) throw new ArgumentNullException(nameof(missions));
            _missions = missions.OrderBy(m => m.Number).ToList();
            if (_missions.Count == 0) throw new ArgumentException("No hay misiones", nameof(missions));
            for (var i = 0; i < _missions.Count; i++)
            {
                if (_missions[i] == null) throw new ArgumentException("Hay una misión vacía", nameof(missions));
                if (_missions[i].Number != i + 1) throw new ArgumentException($"Las misiones van numeradas desde 1 sin saltos: falta la {i + 1}");
                if (_missions[i].Steps.Count == 0) throw new ArgumentException($"La misión {i + 1} no tiene pasos");
            }

            _steps = Enumerable.Repeat(Closed, _missions.Count).ToArray();
            _progress = new int[_missions.Count];
        }

        public event Action<MissionData> MissionOpened;
        /// La misión y el índice del paso al que llegó.
        public event Action<MissionData, int> StepAdvanced;
        public event Action<MissionData> MissionCompleted;

        public IReadOnlyList<MissionData> Missions => _missions;

        public bool IsOpen(int number) => Step(number) != Closed && !IsCompleted(number);
        public bool IsCompleted(int number) => Step(number) >= Get(number).Steps.Count;
        /// El paso actual (Closed si no se abre).
        public int Step(int number) => _steps[Index(number)];
        /// Cuántas veces se cumplió el objetivo del paso actual (por ejemplo, basuras recogidas).
        public int StepProgress(int number) => _progress[Index(number)];
        public MissionData Get(int number) => _missions[Index(number)];

        /// Abre las misiones cuya condición ya se cumple. Se llama al subir de nivel y al cambiar los animales de la selva.
        public void Refresh(int level, int jungleAnimals)
        {
            if (jungleAnimals < 0) throw new ArgumentOutOfRangeException(nameof(jungleAnimals));
            _level = level;
            _jungleAnimals = jungleAnimals;
            foreach (var mission in _missions)
                if (_steps[mission.Number - 1] == Closed && ConditionMet(mission))
                {
                    _steps[mission.Number - 1] = 0;
                    MissionOpened?.Invoke(mission);
                }
        }

        /// Cumple una vez el objetivo del paso actual; al llegar a su cantidad pasa al siguiente. Devuelve false si la
        /// misión no está abierta.
        public bool Advance(int number)
        {
            if (!IsOpen(number)) return false;
            var i = Index(number);
            var mission = _missions[i];
            if (++_progress[i] < Math.Max(1, mission.Steps[_steps[i]].amount)) return true;
            _progress[i] = 0;
            _steps[i]++;
            if (_steps[i] < mission.Steps.Count)
            {
                StepAdvanced?.Invoke(mission, _steps[i]);
                return true;
            }

            MissionCompleted?.Invoke(mission);
            Refresh(_level, _jungleAnimals); // la siguiente puede depender de esta
            return true;
        }

        /// Si un objeto del catálogo ya llegó: lo que ninguna misión desbloquea siempre está; lo demás, al terminar la suya.
        /// Las especies se consultan en LevelProgress.IsSpeciesUnlocked, que es lo que se guarda.
        public bool IsItemUnlocked(string itemId) => _missions.All(m => !m.UnlockItems.Contains(itemId) || IsCompleted(m.Number));

        /// El estado para el guardado: por misión, el par [paso, progreso del paso]. En pares, una misión nueva no
        /// desordena las partidas viejas: simplemente no está en ellas y queda cerrada.
        public int[] ToArray() => _steps.Zip(_progress, (step, progress) => new[] { step, progress }).SelectMany(p => p).ToArray();

        /// Carga lo guardado sin publicar eventos; devuelve cuántos valores se corrigieron.
        public int Load(int[] saved)
        {
            Array.Fill(_steps, Closed);
            Array.Clear(_progress, 0, _progress.Length);
            if (saved == null || saved.Length == 0) return 0;
            // Un largo impar o más misiones que las que hay: lo que sobra se descarta.
            var repaired = saved.Length % 2 + Math.Max(0, saved.Length / 2 - _steps.Length);
            for (var i = 0; i < Math.Min(_steps.Length, saved.Length / 2); i++)
            {
                int savedStep = saved[2 * i], savedProgress = saved[2 * i + 1];
                var steps = _missions[i].Steps.Count;
                _steps[i] = Math.Max(Closed, Math.Min(steps, savedStep));
                var open = _steps[i] != Closed && _steps[i] < steps;
                _progress[i] = open ? Math.Max(0, Math.Min(Math.Max(1, _missions[i].Steps[_steps[i]].amount) - 1, savedProgress)) : 0;
                if (_steps[i] != savedStep || _progress[i] != savedProgress) repaired++;
            }

            return repaired;
        }

        private bool ConditionMet(MissionData mission)
        {
            switch (mission.Condition)
            {
                case MissionCondition.Start: return true;
                case MissionCondition.Level: return _level >= mission.ConditionValue;
                case MissionCondition.AfterMission: return IsCompleted(mission.ConditionValue);
                // Los animales de la selva solo llegan después de abrirla, así que basta con contarlos.
                case MissionCondition.JungleAnimals: return _jungleAnimals >= mission.ConditionValue;
                default: return false;
            }
        }

        private int Index(int number)
        {
            if (number < 1 || number > _missions.Count) throw new ArgumentOutOfRangeException(nameof(number));
            return number - 1;
        }
    }
}
