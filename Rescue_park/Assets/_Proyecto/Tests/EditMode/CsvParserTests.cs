using NUnit.Framework;
using RescueRanch.Core;

namespace RescueRanch.Tests
{
    public class CsvParserTests
    {
        [Test]
        public void SplitsSimpleRows()
        {
            var rows = CsvParser.Parse("a,b,c\n1,2,3\n");
            Assert.AreEqual(2, rows.Count);
            CollectionAssert.AreEqual(new[] { "1", "2", "3" }, rows[1]);
        }

        [Test]
        public void QuotedFieldsKeepCommasAndEscapedQuotes()
        {
            var rows = CsvParser.Parse("x,\"Primavera, verano y otoño\",\"queda a lo más \"\"normal\"\"\"");
            CollectionAssert.AreEqual(new[] { "x", "Primavera, verano y otoño", "queda a lo más \"normal\"" }, rows[0]);
        }

        [Test]
        public void HandlesWindowsLineEndingsAndEmptyFields()
        {
            var rows = CsvParser.Parse("a,,c\r\n,2,\r\n");
            Assert.AreEqual(2, rows.Count);
            CollectionAssert.AreEqual(new[] { "a", "", "c" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "", "2", "" }, rows[1]);
        }

        [Test]
        public void LastRowWithoutNewlineIsRead()
        {
            Assert.AreEqual(2, CsvParser.Parse("a\nb").Count);
        }

        [Test]
        public void SkipsBlankLines()
        {
            Assert.AreEqual(2, CsvParser.Parse("a\n\n\nb\n\n").Count);
        }

        [Test]
        public void ParseWithHeaderMapsColumnsByName()
        {
            var rows = CsvParser.ParseWithHeader("especie,zona\nConejo,Bosque\nTucán,Selva\n");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Tucán", rows[1]["especie"]);
            Assert.AreEqual("Bosque", rows[0]["zona"]);
        }

        [Test]
        public void ParseWithHeaderRejectsRowsWithWrongColumnCount()
        {
            Assert.Throws<System.FormatException>(() => CsvParser.ParseWithHeader("a,b\n1,2,3\n"));
        }

        [Test]
        public void IdsDropAccentsAndSpaces()
        {
            Assert.AreEqual("ZorroRojo", IdUtil.ToId("Zorro rojo"));
            Assert.AreEqual("Tucan", IdUtil.ToId("Tucán"));
            Assert.AreEqual("MesaDePicnic", IdUtil.ToId("Mesa de pícnic"));
            Assert.AreEqual("Arbol", IdUtil.ToId("Árbol"));
        }
    }
}
