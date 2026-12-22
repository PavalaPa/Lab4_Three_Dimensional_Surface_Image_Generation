using System;
using System.Collections.Generic;
using System.Text;

namespace Lab3.Configuration
{
    sealed class InputCfg
    {
        public string FileName { get; set; } = "DepthMap_Test.dat";
        public float ZScale { get; set; } = 1;
        public bool InvertDepth { get; set; }
    }
}
