using System;
using System.Collections.Generic;
using System.Text;

namespace Lab3.Configuration
{
    sealed class CameraCfg
    {
        public float[] Direction { get; set; } = [0, 0, 1];  // от объекта к наблюдателю
        public float Margin { get; set; } = 0.05f;
        public float[] ObjectColor { get; set; } = [0.3f, 0.6f, 0.9f];
        public float[] Background { get; set; } = [0.05f, 0.05f, 0.1f];
    }
}
