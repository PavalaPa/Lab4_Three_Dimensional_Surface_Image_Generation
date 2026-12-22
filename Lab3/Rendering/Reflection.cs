using Lab3.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;

namespace Lab3.Rendering
{
    static class Reflection
    {
        // Ламберт из лекции 3
        public static double Lambert(Vector3 normal, Vector3 lightDirection, double ka, double id)
        {
            Vector3 N = Vector3.Normalize(normal);
            Vector3 L = Vector3.Normalize(lightDirection);

            double cos = Math.Max(0.0, Vector3.Dot(L, N));

            return ka * cos * id;
        }

        // Модель Фонга из [Phong, 1975]
        public static float Phong(float cp, float d, float cosI, float wi, float cosS, float n)
        {
            // отрицательные косинусы отсекаются; без освещения нет блика
            cosI = Math.Max(0, cosI);
            cosS = cosI > 0 ? Math.Max(0, cosS) : 0;

            // Диффузная составляющая
            float diffuse = cp * (cosI * (1 - d) + d);

            // Зеркальная составляющая
            float specular = wi * (float)Math.Pow(cosS, n);

            // Итоговая интенсивность
            return diffuse + specular;
        }

        // Модель Орена-Найара, sigma - в радианах из [oren 1994]
        public static float OrenNayar(Vector3 normal, Vector3 lightDirection, Vector3 viewDirection,
            float rho, float lightIntensity, float sigma)
        {
            // Нормализуем векторы
            normal = Vector3.Normalize(normal);
            lightDirection = Vector3.Normalize(lightDirection);
            viewDirection = Vector3.Normalize(viewDirection);

            // Вычисляем косинусы углов падения и наблюдения
            float cosI = Math.Max(0, Vector3.Dot(normal, lightDirection));
            float cosR = Math.Max(0, Vector3.Dot(normal, viewDirection));

            // Если поверхность не освещается или не видна,
            // возвращаем ноль
            if (cosI <= 0 || cosR <= 0)
                return 0;

            // Вычисляем углы падения и наблюдения
            float thetaI = (float)Math.Acos(cosI);
            float thetaR = (float)Math.Acos(cosR);

            // Определяем alpha и beta
            float alpha = Math.Max(thetaI, thetaR);
            float beta = Math.Min(thetaI, thetaR);

            // Вычисляем коэффициенты A и B
            float sigma2 = sigma * sigma;

            float A = 1 - 0.5f * sigma2 / (sigma2 + 0.33f);
            float B = 0.45f * sigma2 / (sigma2 + 0.09f);

            // Находим направления в плоскости поверхности
            Vector3 lightTangent = lightDirection - normal * cosI;
            Vector3 viewTangent = viewDirection - normal * cosR;

            float cosPhi = 0;

            if (lightTangent.LengthSquared > 0.000001f &&
                viewTangent.LengthSquared > 0.000001f)
            {
                lightTangent = Vector3.Normalize(lightTangent);
                viewTangent = Vector3.Normalize(viewTangent);

                // Косинус разности азимутальных углов
                cosPhi = Vector3.Dot(lightTangent, viewTangent);
            }

            // Ограничиваем косинус диапазоном от 0 до 1
            cosPhi = Math.Max(0, cosPhi);

            // Вычисляем итоговую интенсивность
            float result = (rho / (float)Math.PI) * lightIntensity * cosI * (A + B * cosPhi * (float)Math.Sin(alpha) * (float)Math.Tan(beta));

            return result;
        }

        // Выбор модели по конфигурации.
        // n - нормаль, l - на источник, v - на наблюдателя (все единичные)
        public static (float diffuse, float specular) Shade(ModelCfg p, Vector3 n, Vector3 l, Vector3 v)
        {
            switch (p.Type.ToLowerInvariant())
            {
                case "lambert":
                    return ((float)Lambert(n, l, p.Kd, p.LightIntensity), 0);

                case "phong":
                    float cosI = Vector3.Dot(n, l);
                    float cosS = Vector3.Dot(2 * cosI * n - l, v); // отражённый луч и наблюдатель
                    float total = Phong(p.Kd, p.Ka, cosI, p.Ks, cosS, p.Shininess);
                    float diffuse = Phong(p.Kd, p.Ka, cosI, 0, cosS, p.Shininess);
                    return (diffuse, total - diffuse); // раздельно, чтобы блик был белым

                case "oren_nayar":
                    float sigma = p.Sigma * MathF.PI / 180; // в config.json градусы
                    return (OrenNayar(n, l, v, p.Kd, p.LightIntensity, sigma), 0);

                default:
                    throw new ArgumentException($"Неизвестная модель: {p.Type}");
            }
        }
    }
}
