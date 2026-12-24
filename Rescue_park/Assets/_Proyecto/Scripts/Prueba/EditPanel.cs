using RescueRanch.Sanctuary;
using RescueRanch.UI;
using UnityEngine;

namespace RescueRanch.Playtest
{
    /// Conecta el modo edición con su panel: abre el catálogo, elige lo que se toca y muestra si cabe o por qué no.
    public sealed class EditPanel : MonoBehaviour
    {
        [SerializeField] private TestSceneController _scene;
        [SerializeField] private EditModeController _editMode;
        [SerializeField] private EditView _view;

        // Los textos se arman solo si cambió algo de lo que muestran.
        private (string id, bool carrying, EditError preview, bool lacksPath, EditError last) _shown;
        private int _coins;
        private float _attractiveness;

        private void Start()
        {
            _view.ItemPicked += _editMode.Select;
            _view.UndoRequested += _editMode.Undo;
            _view.DoneRequested += () => _editMode.SetEditing(false);
            _editMode.PointerOverUi = _view.Covers;
        }

        private void LateUpdate()
        {
            if (_editMode.IsEditing != _view.IsOpen)
            {
                if (_editMode.IsEditing) _view.Open(_scene.Catalog.ForSale, _editMode.IsUnlocked, _scene.Level.Level);
                else _view.Close();
                _shown = default;
                _coins = -1;
            }

            if (!_view.IsOpen) return;
            if (_coins != _scene.Wallet.Coins || !Mathf.Approximately(_attractiveness, _scene.Attractiveness))
            {
                (_coins, _attractiveness) = (_scene.Wallet.Coins, _scene.Attractiveness);
                _view.ShowTotals(_coins, _attractiveness);
            }

            var item = _editMode.Carrying?.Item ?? _editMode.Selected;
            var now = (item.Id, _editMode.Carrying != null, _editMode.PreviewResult, _editMode.PreviewLacksPath, _editMode.LastResult);
            if (now == _shown) return;
            _shown = now;
            _view.ShowItem(item, now.Item2, now.LastResult != EditError.None ? now.LastResult : now.PreviewResult, now.PreviewLacksPath);
        }
    }
}
