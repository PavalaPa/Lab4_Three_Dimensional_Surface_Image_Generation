using System;
using System.Collections.Generic;
using System.Text;

namespace Lab3.Data
{
    sealed class DepthMap //карта глубины
    {
        public int Height { get; }
        public int Width { get; }
        public double[,] Data { get; }

        DepthMap(int h, int w, double[,] data) { Height = h; Width = w; Data = data; }

        //формат файла Height, Width, массив double[Height*Width] построчно
        public static DepthMap Load(string path)
        {
            using var fs = File.OpenRead(path);
            using var br = new BinaryReader(fs);

            int h = (int)br.ReadDouble();
            int w = (int)br.ReadDouble();

            if (h <= 0 || w <= 0)
                throw new InvalidDataException("Некорректный файл карты глубины.");

            var data = new double[h, w];
            for (int i = 0; i < h; i++)
                for (int j = 0; j < w; j++)
                    data[i, j] = br.ReadDouble();

            return new DepthMap(h, w, data);
        }
    }
}
