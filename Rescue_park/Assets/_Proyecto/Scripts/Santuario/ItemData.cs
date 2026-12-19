using System.Collections.Generic;
using UnityEngine;

namespace RescueRanch.Sanctuary
{
    /// Un objeto del catálogo como asset. Las columnas salen de docs/datos/catalogo.csv (Rescue Ranch > Importar catálogo);
    /// la grilla usa Definition, que se arma a partir de estos campos.
    [CreateAssetMenu(menuName = "Rescue Ranch/Objeto del catálogo", fileName = "Objeto")]
    public class ItemData : ScriptableObject
    {
        [Header("Desde catalogo.csv")]
        [Tooltip("Id estable en ASCII; también es la clave del nombre en Localization")]
        [SerializeField] private string _id;
        [SerializeField] private ItemCategory _category;
        [Tooltip("Nivel del parque en que se desbloquea")]
        [SerializeField] private int _level = 1;
        [SerializeField] private int _cost;
        [SerializeField] private float _attractiveness;
        [SerializeField] private int _width = 1;
        [SerializeField] private int _height = 1;
        [Tooltip("Se pinta casilla por casilla (caminos, agua, setos, cercas) en vez de colocarse como objeto")]
        [SerializeField] private bool _paintedPerCell;
        [SerializeField] private ItemKind _kind;
        [SerializeField] private bool _countsAsPath;
        [Tooltip("0 = sin límite")]
        [SerializeField] private int _maxPerPark;
        [Tooltip("Solo recintos")]
        [SerializeField] private RescueRanch.Animals.EnclosureSize _enclosureSize;
        [Tooltip("Animales de una especie que caben; solo recintos")]
        [SerializeField] private int _capacity;
        [Tooltip("Nota de diseño; el texto que ve el jugador va en Localization")]
        [SerializeField] private string _ruleNote;

        private ItemDefinition _definition;

        /// Id estable en ASCII.
        public string Id => _id;
        /// Categoría del catálogo.
        public ItemCategory Category => _category;
        /// Nivel en que se desbloquea.
        public int Level => _level;
        /// Costo en monedas.
        public int Cost => _cost;
        /// Atractivo que suma.
        public float Attractiveness => _attractiveness;
        /// Si se pinta casilla por casilla.
        public bool PaintedPerCell => _paintedPerCell;
        /// Nota de diseño con la regla del CSV.
        public string RuleNote => _ruleNote;

        /// Lo que necesita la grilla. Se arma una vez; si se edita el asset en el Editor, OnValidate la rehace.
        public ItemDefinition Definition =>
            _definition ??= new ItemDefinition(_id, _cost, _attractiveness, _width, _height, _kind, _countsAsPath, _maxPerPark, _level, _enclosureSize, _capacity);

        private void OnValidate() => _definition = null;

        /// Copia una fila de catalogo.csv. Lanza FormatException si un valor no se reconoce, sin cambiar nada.
        public void ApplyCsvRow(IReadOnlyDictionary<string, string> row)
        {
            var parsed = CatalogCsv.ParseRow(row);
            var category = CatalogCsv.ParseCategory(row["categoria"]);
            var paintedPerCell = CatalogCsv.ParseChargedPerCell(row["se_cobra_por"]);
            _id = parsed.Id;
            _category = category;
            _level = parsed.Level;
            _cost = parsed.Cost;
            _attractiveness = parsed.Attractiveness;
            _width = parsed.Width;
            _height = parsed.Height;
            _kind = parsed.Kind;
            _countsAsPath = parsed.CountsAsPath;
            _maxPerPark = parsed.MaxPerPark;
            _enclosureSize = parsed.EnclosureSize;
            _capacity = parsed.Capacity;
            _paintedPerCell = paintedPerCell;
            _ruleNote = row["uso_o_regla"];
            _definition = null;
        }
    }
}
