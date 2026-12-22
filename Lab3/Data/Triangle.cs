using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;

namespace Lab3.Data
{
    readonly record struct Triangle(Vector3 A, Vector3 B, Vector3 C) //треугольник
    {
        public Vector3 Normal
        {
            get
            {
                Vector3 n = Vector3.Cross(B - A, C - A); //векторное производение AB x AC = нормаль
                return n.LengthSquared > float.Epsilon ? Vector3.Normalize(n) : Vector3.UnitZ; //если квадрат длины >
                                                                                               //предельно малого положительного числа
                                                                                               //нормализуем, иначе единичный вектор вдоль z
            }
        }
    }

}
