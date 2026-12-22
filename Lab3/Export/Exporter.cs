using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Lab3.Data;

namespace Lab3.Export
{
    static class Exporter
    {
        public static void Save(string path, string format, List<Triangle> triangles)
        {
            switch (format.ToLowerInvariant())
            {
                case "stl":
                    StlExporter.Save(path, triangles);
                    break;

                case "obj":
                    ObjExporter.Save(path, triangles);
                    break;

                case "ply":
                    PlyExporter.Save(path, triangles);
                    break;

                default:
                    throw new ArgumentException(
                        $"Неизвестный формат: {format} (stl, obj, ply)");
            }
        }
    }
}
