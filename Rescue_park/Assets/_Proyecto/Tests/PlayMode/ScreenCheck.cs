using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RescueRanch.Tests
{
    /// Revisa que los textos de una pantalla se lean enteros: que ninguno se corte, se salga de su tarjeta o de la pantalla, ni
    /// quede debajo de otro texto o de otra tarjeta.
    public static class ScreenCheck
    {
        // Lo que se perdona por redondeo, en píxeles del panel.
        private const float Slack = 1.5f;
        // Lo que pinta un fondo: ahí adentro va su texto, y encima de otro texto lo taparía.
        private static readonly string[] Boxes = { "papel", "tarjeta", "boton", "aviso", "objeto", "chip-guardado", "edicion-ayuda", "joystick", "accion", "dialogo-cuerpo" };

        /// Los problemas de todo lo que se ve ahora en esos documentos; vacío si se lee todo.
        public static List<string> Problems(IEnumerable<UIDocument> documents)
        {
            var problems = new List<string>();
            var texts = new List<(TextElement element, Rect drawn, int order)>();
            var boxes = new List<(VisualElement element, int order)>();
            var order = 0;
            foreach (var document in documents.Where(d => d.isActiveAndEnabled && d.rootVisualElement != null).OrderBy(d => d.sortingOrder))
                foreach (var element in document.rootVisualElement.Query<VisualElement>().ToList().Where(IsShown))
                {
                    order++;
                    if (Boxes.Any(element.ClassListContains)) boxes.Add((element, order));
                    if (!(element is TextElement text) || string.IsNullOrWhiteSpace(text.text)) continue;
                    if (text.text.Contains("No translation found")) problems.Add($"Falta el texto: {Name(text)}");
                    var drawn = Drawn(text);
                    CheckFit(text, drawn, problems);
                    drawn = Clip(text, drawn);
                    if (drawn.width > 0f && drawn.height > 0f) texts.Add((text, drawn, order));
                }

            CheckOverlaps(texts, boxes, problems);
            return problems;
        }

        /// Si se ve un texto con ese nombre.
        public static bool Shows(IEnumerable<UIDocument> documents, string name) =>
            documents.Any(d => d.isActiveAndEnabled && d.rootVisualElement.Query<TextElement>(name).ToList().Any(t => IsShown(t) && t.text.Length > 0));

        private static bool IsShown(VisualElement element)
        {
            for (var e = element; e != null; e = e.hierarchy.parent)
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden || e.resolvedStyle.opacity < 0.05f) return false;
            return element.worldBound.width > 0f && element.worldBound.height > 0f;
        }

        // Lo que ocupan las letras de verdad, aunque su caja sea más chica o más grande.
        private static Rect Drawn(TextElement text)
        {
            var content = text.contentRect;
            var wraps = text.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            var size = text.MeasureTextSize(text.text, content.width, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0f,
                VisualElement.MeasureMode.Undefined);
            // Una palabra más ancha que su caja se parte o se sale.
            var word = text.text.Split(' ', '\n').Max(w => text.MeasureTextSize(w, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x);
            size.x = Mathf.Max(size.x, word);
            var align = text.resolvedStyle.unityTextAlign;
            var x = align is TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter ? content.center.x - size.x / 2f
                : align is TextAnchor.UpperRight or TextAnchor.MiddleRight or TextAnchor.LowerRight ? content.xMax - size.x : content.x;
            var y = align is TextAnchor.MiddleLeft or TextAnchor.MiddleCenter or TextAnchor.MiddleRight ? content.center.y - size.y / 2f : content.y;
            return text.LocalToWorld(new Rect(x, y, size.x, size.y));
        }

        private static void CheckFit(TextElement text, Rect drawn, List<string> problems)
        {
            var own = text.LocalToWorld(text.contentRect);
            if (drawn.width > own.width + Slack || drawn.height > own.height + Slack)
                problems.Add($"No cabe en su caja: {Name(text)} mide {drawn.width:0}×{drawn.height:0} y tiene {own.width:0}×{own.height:0}");
            // Un número o una cantidad no se corta en dos líneas.
            if (!text.text.Contains(' ') && drawn.height > text.MeasureTextSize("0", 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).y * 1.5f)
                problems.Add($"Se corta en dos líneas: {Name(text)}");
            for (var parent = text.hierarchy.parent; parent != null; parent = parent.hierarchy.parent)
            {
                if (parent is ScrollView list)
                {
                    var view = list.contentViewport.worldBound;
                    if (drawn.xMin < view.xMin - Slack || drawn.xMax > view.xMax + Slack) problems.Add($"La lista lo corta de lado: {Name(text)}");
                }

                var isScreen = parent.hierarchy.parent == null;
                if (!isScreen && !Boxes.Any(parent.ClassListContains)) continue;
                var bounds = Inside(parent);
                // Lo que está en una lista que se desplaza puede seguir más abajo, pero no hacia el lado.
                var scrolls = InsideScroll(text, parent);
                if (drawn.xMin < bounds.xMin - Slack || drawn.xMax > bounds.xMax + Slack || (!scrolls && (drawn.yMin < bounds.yMin - Slack || drawn.yMax > bounds.yMax + Slack)))
                    problems.Add($"Se sale de {(isScreen ? "la pantalla" : string.Join(".", parent.GetClasses()))}: {Name(text)}");
            }
        }

        // Sin el borde: un texto encima del marco también se ve mal.
        private static Rect Inside(VisualElement element)
        {
            var (box, style) = (element.worldBound, element.resolvedStyle);
            return Rect.MinMaxRect(box.xMin + style.borderLeftWidth, box.yMin + style.borderTopWidth, box.xMax - style.borderRightWidth, box.yMax - style.borderBottomWidth);
        }

        private static bool InsideScroll(VisualElement element, VisualElement until)
        {
            for (var e = element; e != null && e != until; e = e.hierarchy.parent)
                if (e is ScrollView) return true;
            return false;
        }

        // Dentro de una lista solo cuenta lo que se alcanza a ver.
        private static Rect Clip(VisualElement element, Rect rect)
        {
            for (var e = element.hierarchy.parent; e != null; e = e.hierarchy.parent)
                if (e is ScrollView scroll)
                {
                    var view = scroll.contentViewport.worldBound;
                    rect = Rect.MinMaxRect(Mathf.Max(rect.xMin, view.xMin), Mathf.Max(rect.yMin, view.yMin), Mathf.Min(rect.xMax, view.xMax), Mathf.Min(rect.yMax, view.yMax));
                }

            return rect;
        }

        private static void CheckOverlaps(List<(TextElement element, Rect drawn, int order)> texts, List<(VisualElement element, int order)> boxes, List<string> problems)
        {
            for (var i = 0; i < texts.Count; i++)
            {
                for (var j = i + 1; j < texts.Count; j++)
                    if (Overlap(texts[i].drawn, texts[j].drawn)) problems.Add($"Un texto encima de otro: {Name(texts[i].element)} y {Name(texts[j].element)}");
                foreach (var (box, order) in boxes)
                    if (order > texts[i].order && !box.Contains(texts[i].element) && Overlap(texts[i].drawn, Clip(box, box.worldBound)))
                        problems.Add($"Queda tapado: {Name(texts[i].element)} por {string.Join(".", box.GetClasses())} ({box.name})");
            }
        }

        private static bool Overlap(Rect a, Rect b) =>
            Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > Slack && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > Slack;

        private static string Name(TextElement text) => $"«{text.text}» ({(string.IsNullOrEmpty(text.name) ? string.Join(".", text.GetClasses()) : text.name)})";
    }
}
