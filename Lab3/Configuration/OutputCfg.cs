using System;
using System.Collections.Generic;
using System.Text;

namespace Lab3.Configuration
{
    sealed class OutputCfg
    {
        public string FileName { get; set; } = "model.obj";
        public string Format { get; set; } = "obj";
        public string ImageName { get; set; } = "render.bmp";
        public int Width { get; set; } = 800;
        public int Height { get; set; } = 800;
    }
}
