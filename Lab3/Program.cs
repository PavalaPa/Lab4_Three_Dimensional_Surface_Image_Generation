using Lab3.Configuration;
using Lab3.Data;
using Lab3.Export;
using Lab3.Geometry;
using Lab3.Rendering;
using System.Globalization;

// Числа в файлах записываются с точкой
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

try
{
    string cfgPath = args.Length > 0
        ? args[0]
        : "config.json";

    if (!File.Exists(cfgPath))
    {
        cfgPath = Path.Combine(AppContext.BaseDirectory, cfgPath);
    }

    // Загрузка конфигурации
    Config cfg = Config.Load(cfgPath);

    string dir = Path.GetDirectoryName(Path.GetFullPath(cfgPath))!;

    // Загрузка карты глубины
    DepthMap map = DepthMap.Load(Path.Combine(dir, cfg.Input.FileName));
    Console.WriteLine($"Карта глубины: Height={map.Height}, Width={map.Width}");

    // Построение треугольной сетки
    List<Triangle> triangles = MeshBuilder.Build(map, zScale: cfg.Input.ZScale);
    Console.WriteLine($"Треугольников: {triangles.Count}");

    // Экспорт геометрии
    string outPath = Path.Combine(dir,cfg.Output.FileName);

    Exporter.Save(outPath,cfg.Output.Format, triangles);

    Console.WriteLine($"Оболочка: {outPath}");

    // Рендеринг изображения
    string imgPath = Path.Combine(dir, cfg.Output.ImageName);

    Renderer.Render(triangles, cfg, imgPath);

    Console.WriteLine($"Изображение ({cfg.ReflectionModel.Type}): {imgPath}");
}
catch (Exception e)
{
    Console.WriteLine($"Ошибка: {e.Message}");
}