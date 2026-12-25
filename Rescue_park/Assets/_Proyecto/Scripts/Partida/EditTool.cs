using System;
using System.Collections.Generic;
using System.Linq;
using RescueRanch.Sanctuary;
using UnityEngine;

namespace RescueRanch.Game
{
    /// Lo que el jugador tiene en la mano en el modo edición: el cursor, el objeto elegido o el que está moviendo, y si cabe ahí.
    /// C# puro: EditModeController le pasa los controles y ParkEditor hace los cambios.
    public sealed class EditTool
    {
        private readonly SanctuarySession _session;
        private readonly List<ItemDefinition> _items;
        // Los que se pintan casilla por casilla al mantener apretado: caminos, agua, setos y cercas.
        private readonly HashSet<string> _painted;
        // El trazo empezó colocando en el parque: ni al soltar algo que se movía ni al salir del panel apretando.
        private bool _painting;
        // Id del objeto que se está moviendo (0 = ninguno).
        private int _carryingId;
        // La vista previa se recalcula solo si cambió algo: PreviewMove arma y desarma el grupo, y no va en cada cuadro.
        private (Vector2Int cursor, int carrying, int item) _previewKey;
        private bool _previewStale = true;

        public EditTool(SanctuarySession session, IEnumerable<ItemData> forSale)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            if (forSale == null) throw new ArgumentNullException(nameof(forSale));
            var items = forSale.ToList();
            _items = items.Select(i => i.Definition).ToList();
            _painted = new HashSet<string>(items.Where(i => i.PaintedPerCell).Select(i => i.Id));
        }

        /// Colocó, tomó, quitó, deshizo o no se pudo.
        public event Action<EditFeedback> Happened;

        public Vector2Int Cursor { get; private set; }
        public int SelectedIndex { get; private set; }
        public ItemDefinition Selected => _items[SelectedIndex];
        /// Lo que se está moviendo, o null.
        public PlacedItem Carrying => _carryingId == 0 ? null : _session.Grid.GetPlacement(_carryingId);
        /// Lo que se colocaría con un clic: lo que se mueve o lo elegido.
        public ItemDefinition InHand => Carrying?.Item ?? Selected;
        public EditError PreviewResult { get; private set; }
        /// Se puede colocar, pero ahí no atendería a nadie: un servicio sin camino o un basurero lejos de ellos.
        public bool PreviewLacksPath { get; private set; }
        /// El motivo del último rechazo; se borra al mover el cursor.
        public EditError LastResult { get; private set; }

        /// Empieza una sesión de edición con el cursor en esa casilla y las manos vacías.
        public void Begin(Vector2Int cursor)
        {
            Cursor = cursor;
            _previewStale = true;
            _painting = false;
            LetGo();
        }

        /// Termina la sesión. Lo hecho queda firme: no se puede deshacer en la próxima.
        public void End()
        {
            LetGo();
            _session.Editor.ClearHistory();
        }

        /// Cambió el parque o las monedas: lo que cabía puede no caber.
        public void ParkChanged() => _previewStale = true;

        /// Lleva el cursor a esa casilla.
        public void MoveTo(Vector2Int cell)
        {
            if (cell == Cursor) return;
            Cursor = cell;
            LastResult = EditError.None;
        }

        /// Mueve el cursor sin salirse de la grilla.
        public void Step(Vector2Int by) =>
            MoveTo(new Vector2Int(Mathf.Clamp(Cursor.x + by.x, 0, _session.Grid.Width - 1), Mathf.Clamp(Cursor.y + by.y, 0, _session.Grid.Height - 1)));

        /// Si el nivel y las misiones ya abrieron el objeto.
        public bool IsUnlocked(ItemDefinition item) => _session.Level.IsItemUnlocked(item) && _session.Missions.IsItemUnlocked(item.Id);

        /// Elige un objeto del catálogo.
        public void Select(string itemId)
        {
            var index = _items.FindIndex(i => i.Id == itemId);
            if (index < 0) throw new ArgumentException($"{itemId} no se vende en el catálogo", nameof(itemId));
            SelectedIndex = index;
            LetGo();
        }

        /// El siguiente objeto abierto del catálogo (o el anterior, con −1), en orden y dando la vuelta.
        public void SelectNext(int step)
        {
            LetGo();
            for (var i = 1; i <= _items.Count; i++)
            {
                var index = (SelectedIndex + step * i + _items.Count * i) % _items.Count;
                if (!IsUnlocked(_items[index])) continue;
                SelectedIndex = index;
                return;
            }
        }

        /// Se apretó el botón de colocar: suelta lo que se movía o coloca lo elegido.
        public void Press()
        {
            if (_carryingId != 0)
            {
                Drop();
                return;
            }

            Place();
            _painting = true;
        }

        /// El botón sigue apretado: los caminos, el agua y las cercas se pintan casilla por casilla.
        public void Hold()
        {
            if (_painting && _painted.Contains(Selected.Id) && _session.Editor.Preview(Selected, Cursor.x, Cursor.y) == EditError.None) Place();
        }

        /// Se soltó el botón: termina el trazo.
        public void Release() => _painting = false;

        /// Toma lo que hay bajo el cursor para moverlo o, si ya se movía algo, lo suelta ahí.
        public void TakeOrDrop()
        {
            if (_carryingId != 0)
            {
                Drop();
                return;
            }

            _carryingId = _session.Grid.GetPlacementAt(Cursor.x, Cursor.y)?.Id ?? 0;
            if (_carryingId != 0) Happened?.Invoke(EditFeedback.Taken);
        }

        /// Quita lo que hay bajo el cursor.
        public void Remove()
        {
            _carryingId = 0;
            LastResult = _session.Editor.RemoveAt(Cursor.x, Cursor.y);
            Happened?.Invoke(LastResult == EditError.None ? EditFeedback.Removed : EditFeedback.Rejected);
        }

        /// Deshace lo último. Si se estaba moviendo algo, solo se arrepiente de eso.
        public void Undo()
        {
            var carrying = _carryingId != 0;
            LetGo();
            if (carrying || _session.Editor.Undo()) Happened?.Invoke(EditFeedback.Undone);
        }

        /// Pone al día si cabe, con la misma validación que Place y Move. Devuelve si había algo que recalcular.
        public bool RefreshPreview()
        {
            var key = (Cursor, _carryingId, SelectedIndex);
            if (!_previewStale && key == _previewKey) return false;
            (_previewKey, _previewStale) = (key, false);
            var item = InHand;
            PreviewResult = Carrying != null ? _session.Editor.PreviewMove(_carryingId, Cursor.x, Cursor.y) : _session.Editor.Preview(item, Cursor.x, Cursor.y);
            PreviewLacksPath = PreviewResult == EditError.None && _session.Editor.PreviewLacksPath(item, Cursor.x, Cursor.y, _session.Content.Economy);
            return true;
        }

        private void LetGo()
        {
            _carryingId = 0;
            LastResult = EditError.None;
        }

        private void Place()
        {
            LastResult = _session.Editor.Place(Selected, Cursor.x, Cursor.y);
            Happened?.Invoke(LastResult == EditError.None ? EditFeedback.Placed : EditFeedback.Rejected);
        }

        private void Drop()
        {
            LastResult = _session.Editor.Move(_carryingId, Cursor.x, Cursor.y);
            if (LastResult == EditError.None) _carryingId = 0;
            Happened?.Invoke(LastResult == EditError.None ? EditFeedback.Placed : EditFeedback.Rejected);
        }
    }
}
