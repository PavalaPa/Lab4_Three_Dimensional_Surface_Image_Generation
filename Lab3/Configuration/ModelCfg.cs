using System;
using System.Collections.Generic;
using System.Text;

namespace Lab3.Configuration
{
    sealed class ModelCfg
    {
        public string Type { get; set; } = "lambert"; // lambert | phong | oren_nayar
        public float Ka { get; set; } = 0.1f;          // фоновая составляющая
        public float Kd { get; set; } = 0.8f;          // диффузная
        public float Ks { get; set; } = 0.4f;          // зеркальная (Фонг)
        public float Shininess { get; set; } = 32;     // степень блеска (Фонг)
        public float Sigma { get; set; } = 30;         // шероховатость, градусы (Орен-Найар)
        public float LightIntensity { get; set; } = MathF.PI; // Орен-Найар
    }
}
