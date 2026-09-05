using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace Mikaela.Prestamos.Core.Application.Services
{
    /// <summary>
    /// Lector mínimo de archivos .xlsx (OOXML) sin dependencias externas.
    /// Lee las hojas por nombre y devuelve una tabla (filas x columnas) de valores
    /// como string. Soporta cadenas compartidas (sharedStrings) e inlineStr.
    /// </summary>
    internal static class ExcelLector
    {
        private static readonly XNamespace Ss = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        public static Dictionary<string, List<List<string?>>> LeerHojas(byte[] bytes)
        {
            using var ms = new MemoryStream(bytes);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read);

            // Mapa de shared strings (index -> valor).
            var sharedStrings = new List<string>();
            var ssEntry = zip.GetEntry("xl/sharedStrings.xml");
            if (ssEntry != null)
            {
                var doc = XDocument.Load(ssEntry.Open());
                foreach (var si in doc.Root!.Elements(Ss + "si"))
                {
                    var tElements = si.Elements(Ss + "t");
                    var valor = string.Concat(tElements.Select(t => t.Value));
                    // Preservar espacios en los primeros/last del texto.
                    sharedStrings.Add(valor);
                }
            }

            // Mapear nombre de hoja -> ruta del worksheet mediante workbook.xml + rels.
            var sheetByPath = new Dictionary<string, string>();
            var wbEntry = zip.GetEntry("xl/workbook.xml");
            XDocument? wbDoc = wbEntry != null ? XDocument.Load(wbEntry.Open()) : null;
            var relsEntry = zip.GetEntry("xl/_rels/workbook.xml.rels");
            var relsByTarget = new Dictionary<string, string>();
            if (relsEntry != null)
            {
                var relsDoc = XDocument.Load(relsEntry.Open());
                foreach (var rel in relsDoc.Root!.Elements())
                {
                    var id = (string?)rel.Attribute("Id");
                    var target = (string?)rel.Attribute("Target");
                    if (id != null && target != null)
                        relsByTarget[id] = target.Replace(@"\", "/");
                }
            }

            var sheetNameByRid = new Dictionary<string, string>();
            if (wbDoc?.Root != null)
            {
                foreach (var sheet in wbDoc.Root.Elements(Ss + "sheets").Elements(Ss + "sheet"))
                {
                    var name = (string?)sheet.Attribute("name");
                    var rid = (string?)sheet.Attribute(R + "id");
                    if (name != null && rid != null)
                        sheetNameByRid[rid] = name;
                }
            }

            foreach (var kv in sheetNameByRid)
            {
                if (relsByTarget.TryGetValue(kv.Key, out var target))
                {
                    // Normalizar: algunas herramientas escriben "/xl/worksheets/.." (con raíz) y
                    // Excel "worksheets/.." (relativo). Ambos deben terminar en "xl/worksheets/..".
                    var trimmed = target.TrimStart('/');
                    var path = trimmed.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)
                        ? trimmed
                        : "xl/" + trimmed;
                    if (!path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        path += ".xml";
                    sheetByPath[path] = kv.Value;
                }
            }

            var resultado = new Dictionary<string, List<List<string?>>>();
            foreach (var kv in sheetByPath)
            {
                var entry = zip.GetEntry(kv.Key);
                if (entry == null) continue;

                var tabla = new List<List<string?>>();
                var doc = XDocument.Load(entry.Open());
                var sheetData = doc.Root?.Element(Ss + "sheetData");
                if (sheetData == null) continue;

                foreach (var row in sheetData.Elements(Ss + "row"))
                {
                    var rowCells = new List<string?>();
                    int maxCol = 0;
                    var cells = new Dictionary<int, string?>();
                    foreach (var c in row.Elements(Ss + "c"))
                    {
                        var refAttr = (string?)c.Attribute("r");
                        int colIndex = ColumnaDeReferencia(refAttr);
                        var tipo = (string?)c.Attribute("t");
                        var v = (string?)c.Element(Ss + "v")?.Value;
                        if (tipo == "s" && v != null && int.TryParse(v, out var idx) && idx < sharedStrings.Count)
                        {
                            cells[colIndex] = sharedStrings[idx];
                        }
                        else if (tipo == "inlineStr")
                        {
                            var isNode = c.Element(Ss + "is");
                            cells[colIndex] = isNode != null
                                ? string.Concat(isNode.Elements(Ss + "t").Select(t => t.Value))
                                : null;
                        }
                        else if (tipo == "b")
                        {
                            cells[colIndex] = v == "1" ? "VERDADERO" : "FALSO";
                        }
                        else
                        {
                            // Numérico o fecha serial: se conserva como texto.
                            cells[colIndex] = v;
                        }
                        if (colIndex > maxCol) maxCol = colIndex;
                    }
                    for (int i = 1; i <= maxCol; i++)
                        rowCells.Add(cells.TryGetValue(i, out var val) ? val : null);
                    tabla.Add(rowCells);
                }
                resultado[kv.Value] = tabla;
            }

            return resultado;
        }

        private static int ColumnaDeReferencia(string? refAttr)
        {
            if (string.IsNullOrEmpty(refAttr)) return 1;
            // "A1", "BC12", etc. Extraer la parte de letras.
            var letras = new string(refAttr.TakeWhile(ch => (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z')).ToArray());
            if (letras.Length == 0) return 1;
            int col = 0;
            foreach (var ch in letras)
                col = col * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
            return col;
        }
    }
}
