using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;
using Lab3.Data;
namespace Lab3.Geometry
{
    static class MeshBuilder
    {
        static Vector3 P(DepthMap m, int i, int j, float zScale) //принимает карту глубины, индекс строки, индекс столбца, масштаб глубины
            => new Vector3(j, i, (float)m.Data[i, j] * zScale); //возвращаем полигон 

        public static List<Triangle> Build(DepthMap m, float zScale) //создаем треугольнк
        {
            var tris = new List<Triangle>();
            for (int i = 0; i < m.Height - 1; i++)
            {
                for (int j = 0; j < m.Width - 1; j++)
                {
                    //нулевая глубина - нет объекта. ячейку пропускаем
                    if (m.Data[i, j] == 0 || m.Data[i, j + 1] == 0 ||
                        m.Data[i + 1, j] == 0 || m.Data[i + 1, j + 1] == 0)
                        continue;
                    //в четырехугольнике:
                    Vector3 a = P(m, i, j, zScale);          // верх-лево
                    Vector3 b = P(m, i + 1, j, zScale);      // низ-лево
                    Vector3 c = P(m, i, j + 1, zScale);      // верх-право
                    Vector3 d = P(m, i + 1, j + 1, zScale);  // низ-право

                    //сощдаем треугольники
                    tris.Add(new Triangle(a, b, c));
                    tris.Add(new Triangle(c, b, d));
                }
            }
            return tris;
        }
    }
}
