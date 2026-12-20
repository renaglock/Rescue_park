using System.Collections.Generic;
using UnityEngine.UIElements;

namespace RescueRanch.UI
{
    /// Las filas de metas (nombre, barra y valor) del HUD y del recuento. Reusa las filas que ya existen.
    public static class GoalRows
    {
        public static void Fill(VisualElement container, IReadOnlyList<GoalBar> goals, string rowClass, string nameClass, string valueClass,
            float fillScale = 1f)
        {
            while (container.childCount > goals.Count) container.RemoveAt(container.childCount - 1);
            while (container.childCount < goals.Count)
            {
                var row = new VisualElement();
                row.AddToClassList(rowClass);
                row.AddToClassList("fila");
                var name = new Label();
                name.AddToClassList(nameClass);
                var bar = new VisualElement();
                bar.AddToClassList("barra");
                var fill = new VisualElement();
                fill.AddToClassList("barra-relleno");
                bar.Add(fill);
                var value = new Label();
                value.AddToClassList(valueClass);
                row.Add(name);
                row.Add(bar);
                row.Add(value);
                container.Add(row);
            }

            for (var i = 0; i < goals.Count; i++)
            {
                var row = container[i];
                ((Label)row[0]).text = Texts.Get(goals[i].Key);
                row[1][0].style.width = Length.Percent(goals[i].Fill * fillScale * 100f);
                ((Label)row[2]).text = goals[i].Value;
            }
        }
    }
}
