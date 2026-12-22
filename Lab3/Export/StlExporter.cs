using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using OpenTK.Mathematics;
using Lab3.Data;

namespace Lab3.Export 
{
    static class StlExporter //Экспорт в ASCII STL
    {
        public static void Save(string path, List<Triangle> tris)
        {
            var ci = CultureInfo.InvariantCulture; // точка, а не запятая. иначе ломается
            using var sw = new StreamWriter(path);

            sw.WriteLine("solid depthmap");

            foreach (var t in tris)
            {
                Vector3 n = t.Normal;
                sw.WriteLine(string.Format(ci, "  facet normal {0} {1} {2}", n.X, n.Y, n.Z));
                sw.WriteLine("    outer loop");

                sw.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", t.A.X, t.A.Y, t.A.Z));
                sw.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", t.B.X, t.B.Y, t.B.Z));
                sw.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", t.C.X, t.C.Y, t.C.Z));

                sw.WriteLine("    endloop");
                sw.WriteLine("  endfacet");
            }

            sw.WriteLine("endsolid depthmap");
        }
    }
}
