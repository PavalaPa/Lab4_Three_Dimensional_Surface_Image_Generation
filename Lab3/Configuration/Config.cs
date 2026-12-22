using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Lab3.Configuration
{
    sealed class Config
    {
        public InputCfg Input { get; set; } = new();
        public OutputCfg Output { get; set; } = new();
        public ModelCfg ReflectionModel { get; set; } = new();
        public LightCfg Light { get; set; } = new();
        public CameraCfg Camera { get; set; } = new();

        public static Config Load(string path)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            };

            return JsonSerializer.Deserialize<Config>(File.ReadAllText(path), options) ?? throw new InvalidDataException("Пустой файл конфигурации.");
        }
    }
}
