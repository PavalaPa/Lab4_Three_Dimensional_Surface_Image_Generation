using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Lab3.Data;

namespace Lab3.Export
{
    static class PlyExporter // Экспорт в PLY
    {
        public static void Save(string path, List<Triangle> tris)
        {
            var ci = CultureInfo.InvariantCulture;

            using var sw = new StreamWriter(path);

            int vertexCount = tris.Count * 3;

            // Заголовок PLY
            sw.WriteLine("ply");
            sw.WriteLine("format ascii 1.0");

            sw.WriteLine($"element vertex {vertexCount}");
            sw.WriteLine("property float x");
            sw.WriteLine("property float y");
            sw.WriteLine("property float z");

            sw.WriteLine("property float nx");
            sw.WriteLine("property float ny");
            sw.WriteLine("property float nz");

            sw.WriteLine($"element face {tris.Count}");
            sw.WriteLine("property list uchar int vertex_indices");
            sw.WriteLine("end_header");

            // Координаты вершин и их нормали
            foreach (var t in tris)
            {
                var n = t.Normal;

                sw.WriteLine(string.Format(
                    ci, "{0} {1} {2} {3} {4} {5}",
                    t.A.X, t.A.Y, t.A.Z, n.X, n.Y, n.Z));

                sw.WriteLine(string.Format(
                    ci, "{0} {1} {2} {3} {4} {5}",
                    t.B.X, t.B.Y, t.B.Z, n.X, n.Y, n.Z));

                sw.WriteLine(string.Format(
                    ci, "{0} {1} {2} {3} {4} {5}",
                    t.C.X, t.C.Y, t.C.Z, n.X, n.Y, n.Z));
            }

            // Индексы треугольников
            for (int i = 0; i < tris.Count; i++)
            {
                int index = i * 3;

                sw.WriteLine(
                    $"3 {index} {index + 1} {index + 2}");
            }
        }
    }
}
