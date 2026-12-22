using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
using OpenTK.Graphics.OpenGL4;
using Lab3.Data;
using Lab3.Geometry;
using Lab3.Export;

namespace Lab3.Legacy
{
    static class LegacyProgram_lab3
    {
        public static void Run()
        {
            // 1. Чтение карты глубины
            Console.Write("Путь к файлу карты глубины (.dat): ");

            string path = (Console.ReadLine() ?? "")
                .Trim()
                .Trim('"');

            DepthMap map = DepthMap.Load(path);

            Console.WriteLine(
                $"Карта глубины: Height={map.Height}, Width={map.Width}");

            // 2. Построение оболочки
            List<Triangle> mesh =
                MeshBuilder.Build(map, zScale: 1.0f);

            Console.WriteLine($"Треугольников: {mesh.Count}");

            // 3. Экспорт в STL
            string stlPath = Path.ChangeExtension(path, ".stl");

            StlExporter.Save(stlPath, mesh);

            Console.WriteLine($"Сохранено: {stlPath}");

            // 4. Визуализация OpenGL
            var native = new NativeWindowSettings
            {
                ClientSize = new Vector2i(1000, 700),
                Title = "Depth map viewer",
                Profile = ContextProfile.Core,
                Flags = ContextFlags.ForwardCompatible,
                APIVersion = new Version(3, 3)
            };

            using var window = new Viewer(
                GameWindowSettings.Default,
                native,
                mesh);

            window.Run();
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
                Matrix4 proj = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(45f),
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


    }
}
