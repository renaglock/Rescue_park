using RescueRanch.Sanctuary;
using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Game
{
    /// Conecta el modo edición con su panel: abre el catálogo, elige lo que se toca y muestra si cabe o por qué no.
    public sealed class EditPanel : MonoBehaviour
    {
        [SerializeField] private SanctuaryController _scene;
        [SerializeField] private EditModeController _editMode;
        [SerializeField] private EditView _view;

        // Los textos se arman solo si cambió algo de lo que muestran.
        private (string id, bool carrying, EditError preview, bool lacksPath, EditError last, ControlScheme controls) _shown;
        private int _coins;
        private float _attractiveness;

        private void Start()
        {
            _view.ItemPicked += id => _editMode.Tool.Select(id);
            _view.UndoRequested += () => _editMode.Tool.Undo();
            _view.DoneRequested += () => _editMode.SetEditing(false);
            _editMode.PointerOverUi = _view.Covers;
        }

        private void LateUpdate()
        {
            if (_editMode.IsEditing != _view.IsOpen)
            {
                if (_editMode.IsEditing) _view.Open(_scene.Catalog.ForSale, _editMode.Tool.IsUnlocked, _scene.Session.Level.Level);
                else _view.Close();
                _shown = default;
                _coins = -1;
            }

            if (!_view.IsOpen) return;
            var session = _scene.Session;
            if (_coins != session.Wallet.Coins || !Mathf.Approximately(_attractiveness, session.Today.Attractiveness))
            {
                (_coins, _attractiveness) = (session.Wallet.Coins, session.Today.Attractiveness);
                _view.ShowTotals(_coins, _attractiveness);
            }

            var tool = _editMode.Tool;
            var item = tool.InHand;
            var now = (item.Id, tool.Carrying != null, tool.PreviewResult, tool.PreviewLacksPath, tool.LastResult, ControlHints.Current);
            if (now == _shown) return;
            _shown = now;
            _view.ShowItem(item, now.Item2, now.LastResult != EditError.None ? now.LastResult : now.PreviewResult, now.PreviewLacksPath);
        }
    }
}
