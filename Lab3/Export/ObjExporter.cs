using Lab3.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;


namespace Lab3.Export
{
    static class ObjExporter // Экспорт в OBJ
    {
        public static void Save(string path, List<Triangle> tris)
        {
            var ci = CultureInfo.InvariantCulture;

            using var sw = new StreamWriter(path);

            // Записываем вершины
            foreach (var t in tris)
            {
                sw.WriteLine(string.Format(
                    ci, "v {0} {1} {2}",
                    t.A.X, t.A.Y, t.A.Z));

                sw.WriteLine(string.Format(
                    ci, "v {0} {1} {2}",
                    t.B.X, t.B.Y, t.B.Z));

                sw.WriteLine(string.Format(
                    ci, "v {0} {1} {2}",
                    t.C.X, t.C.Y, t.C.Z));
            }

            // Записываем нормали
            foreach (var t in tris)
            {
                var n = t.Normal;

                sw.WriteLine(string.Format(
                    ci, "vn {0} {1} {2}", // одна нормаль на треугольник
                    n.X, n.Y, n.Z));
            }

            // Записываем грани
            int index = 1;

            for (int i = 0; i < tris.Count; i++)
            {
                int normalIndex = i + 1;

                sw.WriteLine(
                    $"f {index}//{normalIndex} " +
                    $"{index + 1}//{normalIndex} " +
                    $"{index + 2}//{normalIndex}");

                index += 3;
            }
        }
    }
}
