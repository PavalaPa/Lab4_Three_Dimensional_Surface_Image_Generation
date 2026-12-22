//ЛР3 Конвертация карты глубины, вариант 11: C#, формат .stl (ASCII)

using System.Globalization;
using System.Text;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

//1. Чтение карты глубины
Console.Write("Путь к файлу карты глубины (.dat): ");
string path = (Console.ReadLine() ?? "").Trim().Trim('"');
DepthMap map = DepthMap.Load(path);
Console.WriteLine($"Карта глубины: Height={map.Height}, Width={map.Width}");

//2. Построение трёхмерной оболочки
List<Triangle> mesh = MeshBuilder.Build(map, zScale: 1.0f);//zScale - масштаб глубины относительно шага сетки
Console.WriteLine($"Треугольников: {mesh.Count}");

//3. Экспорт в .stl
string stlPath = Path.ChangeExtension(path, ".stl");
StlExporter.Save(stlPath, mesh);
Console.WriteLine($"Сохранено: {stlPath}");

//4. Визуализация в OpenGL
var native = new NativeWindowSettings  //создаем графическое окно 
{
    ClientSize = new Vector2i(1000, 700),
    Title = "Depth map viewer  (ЛКМ - вращение, колесо - масштаб, W - каркас, Esc - выход)",
    //OpenGL 3.3 core
    Profile = ContextProfile.Core,
    Flags = ContextFlags.ForwardCompatible,
    APIVersion = new Version(3, 3),
};
using (var window = new Viewer(GameWindowSettings.Default, native, mesh))
{
    window.Run();
}



//Данные

readonly record struct Triangle(Vector3 A, Vector3 B, Vector3 C) //треугольник
{
    public Vector3 Normal
    {
        get
        {
            Vector3 n = Vector3.Cross(B - A, C - A); //векторное производение AB x AC = нормаль
            return n.LengthSquared > float.Epsilon ? Vector3.Normalize(n) : Vector3.UnitZ; //если квадрат длины >
                                                                                           //предельно малого положительного числа
                                                                                           //нормализуем, иначе единичный вектор вдоль z
        }
    }
}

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



//Построение сетки


static class MeshBuilder
{
    static Vector3 P(DepthMap m, int i, int j, float zScale) //принимает карту глубины, индекс строки, индекс столбца, масштаб глубины
        => new Vector3(j, i, (float)m.Data[i, j] * zScale); //возвращаем полигон 

    public static List<Triangle> Build(DepthMap m, float zScale) //создаем треугольнк
    {
        var tris = new List<Triangle>();
        for (int i = 0; i < m.Height - 1; i++)
        {
            for (int j = 0; j < m.Width - 1; j++)
            {
                //нулевая глубина - нет объекта. ячейку пропускаем
                if (m.Data[i, j] == 0 || m.Data[i, j + 1] == 0 ||
                    m.Data[i + 1, j] == 0 || m.Data[i + 1, j + 1] == 0)
                    continue;
                //в четырехугольнике:
                Vector3 a = P(m, i, j, zScale);          // верх-лево
                Vector3 b = P(m, i + 1, j, zScale);      // низ-лево
                Vector3 c = P(m, i, j + 1, zScale);      // верх-право
                Vector3 d = P(m, i + 1, j + 1, zScale);  // низ-право

                //сощдаем треугольники
                tris.Add(new Triangle(a, b, c));
                tris.Add(new Triangle(c, b, d));
            }
        }
        return tris;
    }
}


//Экспорт в ASCII STL

static class StlExporter
{
    public static void Save(string path, List<Triangle> tris)
    {
        var ci = CultureInfo.InvariantCulture; // точка, а не запятая. иначе ломается
        using var sw = new StreamWriter(path);

        sw.WriteLine("solid depthmap");

        foreach (var t in tris)
        {
            Vector3 n = t.Normal;
            sw.WriteLine(string.Format(ci, "  facet normal {0} {1} {2}", n.X, n.Y, n.Z));
            sw.WriteLine("    outer loop");

            sw.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", t.A.X, t.A.Y, t.A.Z));
            sw.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", t.B.X, t.B.Y, t.B.Z));
            sw.WriteLine(string.Format(ci, "      vertex {0} {1} {2}", t.C.X, t.C.Y, t.C.Z));

            sw.WriteLine("    endloop");
            sw.WriteLine("  endfacet");
        }

        sw.WriteLine("endsolid depthmap");
    }
}




//Окно OpenGL (современный OpenGL 3.3 core: шейдеры + VBO)
sealed class Viewer : GameWindow
{
    // Вершинный шейдер: позиция -> экран
    const string VertexSrc = """
        #version 330 core
        layout(location = 0) in vec3 aPos;
        layout(location = 1) in float aK;
        uniform mat4 uModel;
        uniform mat4 uProj;
        out vec3 vPos;
        out float vK;
        void main()
        {
            vec4 p = uModel * vec4(aPos, 1.0);
            vPos = p.xyz;
            vK = aK;
            gl_Position = uProj * p;
        }
        """;

    // Фрагментный шейдер: цвет по глубине + простой свет
    const string FragmentSrc = """
        #version 330 core
        in vec3 vPos;
        in float vK;
        out vec4 FragColor;
        void main()
        {
            vec3 n = normalize(cross(dFdx(vPos), dFdy(vPos)));
            float light = 0.3 + 0.7 * abs(n.z);
            FragColor = vec4(vec3(vK, 0.55, 1.0 - vK) * light, 1.0);
        }
        """;

    readonly List<Triangle> _mesh;
    int _vao, _prog, _vertexCount, _locModel, _locProj; // _vao - описание формата данных на GPU _prog - скомпилированная шейдерная программа
                                                        // _vertexCount - сколько вершин рисовать _locModel/_locProj - uniform-переменные в шейдере
    float _rotX = 20f, _rotY = 0f, _dist = 10f; //углы поворота и расстояние до камеры
    Vector3 _center;
    bool _wireframe; //режим каркаса

    public Viewer(GameWindowSettings gws, NativeWindowSettings nws, List<Triangle> mesh)
        : base(gws, nws)
    {
        _mesh = mesh;
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        GL.ClearColor(0.10f, 0.15f, 0.30f, 1f);
        GL.Enable(EnableCap.DepthTest);

        //находим границы модели
        Vector3 min = new(float.MaxValue);
        Vector3 max = new(float.MinValue);

        foreach (var t in _mesh)
        {
            min = Vector3.ComponentMin(min, t.A);
            min = Vector3.ComponentMin(min, t.B);
            min = Vector3.ComponentMin(min, t.C);

            max = Vector3.ComponentMax(max, t.A);
            max = Vector3.ComponentMax(max, t.B);
            max = Vector3.ComponentMax(max, t.C);
        }

        _center = (min + max) / 2f;
        _dist = Math.Max(1f, (max - min).Length) * 1.2f;

        float zRange = Math.Max(1e-6f, max.Z - min.Z);

        //подготавливаем вершины
        var data = new List<float>();

        foreach (var t in _mesh)
        {
            foreach (var v in new[] { t.A, t.B, t.C })
            {
                data.Add(v.X);
                data.Add(v.Y);
                data.Add(v.Z);
                data.Add((v.Z - min.Z) / zRange);
            }
        }

        _vertexCount = data.Count / 4;

        //загружаем данные на видеокарту
        _vao = GL.GenVertexArray();
        GL.BindVertexArray(_vao);

        GL.BindBuffer(BufferTarget.ArrayBuffer, GL.GenBuffer());
        GL.BufferData(BufferTarget.ArrayBuffer, data.Count * sizeof(float), data.ToArray(), BufferUsageHint.StaticDraw);

        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
        GL.VertexAttribPointer(1, 1, VertexAttribPointerType.Float, false, 4 * sizeof(float), 3 * sizeof(float));

        GL.EnableVertexAttribArray(0);
        GL.EnableVertexAttribArray(1);

        //создаём шейдерную программу
        _prog = GL.CreateProgram();

        GL.AttachShader(_prog, MakeShader(ShaderType.VertexShader, VertexSrc));
        GL.AttachShader(_prog, MakeShader(ShaderType.FragmentShader, FragmentSrc));

        GL.LinkProgram(_prog);
        Console.WriteLine(GL.GetProgramInfoLog(_prog));

        _locModel = GL.GetUniformLocation(_prog, "uModel");
        _locProj = GL.GetUniformLocation(_prog, "uProj");
    }

    static int MakeShader(ShaderType type, string src)
    {
        int s = GL.CreateShader(type);
        GL.ShaderSource(s, src + "\n");
        GL.CompileShader(s);
        Console.Write(GL.GetShaderInfoLog(s));// вывод логов
        return s;
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        GL.Viewport(0, 0, e.Width, e.Height);
    }

    //Вызываетсч каждый кадо, тут рисуем сцену
    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        //Модель: в центр, повернуть, отодвинуть от камеры
        Matrix4 model = Matrix4.CreateTranslation(-_center)
                      * Matrix4.CreateRotationY(MathHelper.DegreesToRadians(_rotY))
                      * Matrix4.CreateRotationX(MathHelper.DegreesToRadians(_rotX))
                      * Matrix4.CreateTranslation(0f, 0f, -_dist);
        Matrix4 proj = Matrix4.CreatePerspectiveFieldOfView( MathHelper.DegreesToRadians(45f), 
            ClientSize.X / (float)Math.Max(1, ClientSize.Y), _dist * 0.01f, _dist * 20f);

        GL.UseProgram(_prog);
        GL.UniformMatrix4(_locModel, false, ref model);
        GL.UniformMatrix4(_locProj, false, ref proj);
        GL.PolygonMode(TriangleFace.FrontAndBack, _wireframe ? PolygonMode.Line : PolygonMode.Fill);
        GL.BindVertexArray(_vao);
        GL.DrawArrays(PrimitiveType.Triangles, 0, _vertexCount);

        SwapBuffers();
    }

    protected override void OnMouseMove(MouseMoveEventArgs e) //движенеи мыши
    {
        base.OnMouseMove(e);
        if (MouseState.IsButtonDown(MouseButton.Left))
        {
            _rotY += e.DeltaX * 0.4f;
            _rotX += e.DeltaY * 0.4f;
        }
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e) //прокрутка колесика
    {
        base.OnMouseWheel(e);
        _dist *= e.OffsetY > 0 ? 0.9f : 1.1f;
    }

    protected override void OnKeyDown(KeyboardKeyEventArgs e) // нажатие клавиш
    {
        base.OnKeyDown(e);
        if (e.Key == Keys.W) _wireframe = !_wireframe;
        if (e.Key == Keys.Escape) Close();
    }
}