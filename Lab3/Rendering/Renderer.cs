using Lab3.Configuration;
using Lab3.Data;
using OpenTK.Compute.OpenCL;
using OpenTK.Mathematics;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace Lab3.Rendering
{
    static class Renderer
    {
        static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        public static void Render(List<Triangle> triangles, Config cfg, string path)
        {
            int w = cfg.Output.Width;
            int h = cfg.Output.Height;

            if (triangles.Count == 0) // проверка на наличие треугольников
                throw new InvalidOperationException("Меш не содержит треугольников.");

            Vector3 v = Vector3.Normalize(V(cfg.Camera.Direction));
            Vector3 l = Vector3.Normalize(V(cfg.Light.Direction));

            Vector3 lightColor = V(cfg.Light.Color);
            Vector3 objColor = V(cfg.Camera.ObjectColor);

            // Постоение базиса камеры
            Vector3 up = MathF.Abs(v.Y) > 0.99f
                ? -Vector3.UnitZ
                : Vector3.UnitY;

            Vector3 right = Vector3.Normalize(Vector3.Cross(up, v));

            up = Vector3.Cross(v, right);

            // Проецируем вершины всех треугольников

            var projected = new List<(Vector3 A, Vector3 B, Vector3 C)>();
            // Нач границы
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;

            Vector3 Project(Vector3 point)
            {
                return new Vector3(Vector3.Dot(point, right), Vector3.Dot(point, up), Vector3.Dot(point, v)); // В систему координат камеры
            }

            void UpdateBounds(Vector3 p) // Обновляем мин-макс значения
            {
                minX = MathF.Min(minX, p.X);
                maxX = MathF.Max(maxX, p.X);
                minY = MathF.Min(minY, p.Y);
                maxY = MathF.Max(maxY, p.Y);
            }

            foreach (var t in triangles)
            {
                Vector3 a = Project(t.A);
                Vector3 b = Project(t.B);
                Vector3 c = Project(t.C);

                projected.Add((a, b, c));

                UpdateBounds(a);
                UpdateBounds(b);
                UpdateBounds(c);
            }

            // Масштабирование под размер изображения
            float scale = (1 - 2 * cfg.Camera.Margin) * MathF.Min(w / MathF.Max(maxX - minX, 1e-6f), h / MathF.Max(maxY - minY, 1e-6f));

            Vector3 ToScreen(Vector3 p) // Перевод в экранные координаты
            {
                return new Vector3(
                    w / 2f + (p.X - (minX + maxX) / 2f) * scale,
                    h / 2f - (p.Y - (minY + maxY) / 2f) * scale,
                    p.Z);
            }

            // Перевод координат в пиксели
            for (int i = 0; i < projected.Count; i++)
            {
                var t = projected[i];

                projected[i] = (
                    ToScreen(t.A),
                    ToScreen(t.B),
                    ToScreen(t.C));
            }

            var image = new Vector3[w * h];
            var zbuf = new float[w * h];

            Array.Fill(image, V(cfg.Camera.Background));
            Array.Fill(zbuf, float.NegativeInfinity);

            // Растеризация треугольников
            for (int i = 0; i < triangles.Count; i++)
            {
                var t = triangles[i]; // Исходный треугольник
                var p = projected[i]; // Его проецорованные координаты

                Vector3 a = p.A;
                Vector3 b = p.B;
                Vector3 c = p.C;

                float area = Edge(a, b, c.X, c.Y);

                if (MathF.Abs(area) < 1e-8f) // Вырожденный треугольник
                    continue;

                int x0 = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X)));

                int x1 = Math.Min(w - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));

                int y0 = Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));

                int y1 = Math.Min(h - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));

                // Нормаль всего треугольника
                Vector3 n = t.Normal;

                // Видим обратную сторону
                if (Vector3.Dot(n, v) < 0)
                    n = -n;

                var (diffuse, specular) = Reflection.Shade(cfg.ReflectionModel, n, l, v); // Вызаваем Shade

                Vector3 color = (objColor * diffuse + new Vector3(specular)) * lightColor;

                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        //Барицентрические координаты (позволяют определить положение точки относительно треугольника)
                        float wa = Edge(b, c, x + 0.5f, y + 0.5f) / area;

                        float wb = Edge(c, a, x + 0.5f, y + 0.5f) / area;

                        float wc = 1 - wa - wb;

                        if (wa < 0 || wb < 0 || wc < 0) // Находится ли точка внутри треугольника
                            continue;

                        // Получаем глубину
                        float z = wa * a.Z + wb * b.Z + wc * c.Z;

                        int k = y * w + x;

                        if (z <= zbuf[k]) // Сравнение глубин
                            continue;

                        zbuf[k] = z;
                        image[k] = color;
                    }
                }
            }

            SaveBmp(path, image, w, h);
        }

        static float Edge(Vector3 a, Vector3 b, float x, float y)
        {
            return (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);
        }

        // BMP 24 бита
        static void SaveBmp(string path, Vector3[] image, int w, int h)
        {
            using var bitmap = new Bitmap(w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector3 c = image[y * w + x];

                    int r = (int)(Math.Clamp(c.X, 0, 1) * 255);
                    int g = (int)(Math.Clamp(c.Y, 0, 1) * 255);
                    int b = (int)(Math.Clamp(c.Z, 0, 1) * 255);

                    bitmap.SetPixel(x, y, Color.FromArgb(r, g, b));
                }
            }

            bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Bmp);
        }
    }
}