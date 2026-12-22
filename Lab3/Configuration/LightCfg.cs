using System;
using System.Collections.Generic;
using System.Text;

namespace Lab3.Configuration
{
    sealed class LightCfg
    {
        public float[] Direction { get; set; } = [-1, 1, 1]; // от поверхности к источнику
        public float[] Color { get; set; } = [1, 1, 1];
    }
}
