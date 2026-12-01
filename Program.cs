global using Raylib_cs;
global using static Raylib_cs.Raylib;
global using System.Collections.Generic;
global using System.Numerics;
global using Assets;
global using Physics;
global using Loading;
using System;
using ImGuiNET;
using UI;


namespace Program
{
    
    public class Program
    {
        public static void Main(string[] args)
        {
            SimulationConfig config = Loader.LoadRawConfig(args);

            // Inicializa sempre em tamanho seguro com borda (evita bug de janela OpenGL sem borda/transparente no Windows + GPUs AMD/OBS quando tamanho >= monitor)
            InitWindow(800, 450, "CollisionSIM");
            SetTargetFPS(60);

            int monitor = GetCurrentMonitor();
            int monW = GetMonitorWidth(monitor);
            int monH = GetMonitorHeight(monitor);

            int maxW = monW > 320 ? monW - 16 : Math.Max(320, config.screenWidth);
            int maxH = monH > 280 ? monH - 68 : Math.Max(240, config.screenHeight);

            int screenWidth = Math.Clamp(config.screenWidth, 320, maxW);
            int screenHeight = Math.Clamp(config.screenHeight, 240, maxH);
            config.screenWidth = screenWidth;
            config.screenHeight = screenHeight;

            SetWindowSize(screenWidth, screenHeight);
            if (monW > 0 && monH > 0)
            {
                Vector2 monPos = GetMonitorPosition(monitor);
                int winX = (int)monPos.X + Math.Max(8, (monW - screenWidth) / 2);
                int winY = (int)monPos.Y + Math.Max(30, (monH - 40 - screenHeight) / 2);
                SetWindowPosition(winX, winY);
            }

            // Desenha imediatamente o primeiro frame opaco antes de qualquer processamento pesado
            BeginDrawing();
            ClearBackground(Color.Black);
            EndDrawing();

            Loader.InitializeRandomParticles(config);

            float dt = config.dt;
            List<Particle> particles = config.particles;

            using rlImGui imgui = new rlImGui();
            imgui.Load(screenWidth, screenHeight);

            bool isPaused = false;
            bool showDirection = true;
            Particle? selectedParticle = null;
            int selectedIndex = -1;

            while (!WindowShouldClose())
            {
                screenWidth = GetScreenWidth();
                screenHeight = GetScreenHeight();
                // Pausar / Continuar com ESPAÇO ou tecla P
                if (IsKeyPressed(KeyboardKey.Space) || IsKeyPressed(KeyboardKey.P))
                {
                    isPaused = !isPaused;
                }

                // Alternar visualização do vetor de direção com tecla D
                if (IsKeyPressed(KeyboardKey.D))
                {
                    showDirection = !showDirection;
                }

                // Seleção com clique esquerdo do mouse (ignora se o clique foi em cima de uma janela do ImGui)
                if (IsMouseButtonPressed(MouseButton.Left) && !ImGui.GetIO().WantCaptureMouse)
                {
                    Vector2 mousePos = GetMousePosition();
                    Particle? clicked = null;
                    int clickedIdx = -1;

                    for (int i = 0; i < particles.Count; i++)
                    {
                        Particle p = particles[i];
                        float dx = mousePos.X - p.posX;
                        float dy = mousePos.Y - p.posY;
                        if (MathF.Sqrt(dx * dx + dy * dy) <= p.radius + 4f)
                        {
                            clicked = p;
                            clickedIdx = i;
                            break;
                        }
                    }

                    selectedParticle = clicked;
                    selectedIndex = clickedIdx;
                }

                if (!isPaused)
                {
                    PhysicsEngine.MoveParticles(particles, dt);
                    PhysicsEngine.ParticleCollision(particles);
                    PhysicsEngine.wallCollision(particles, screenWidth, screenHeight);
                }

                BeginDrawing();
                ClearBackground(Color.Black);

                foreach (Particle particle in particles)
                {
                    int drawX = (int)MathF.Round(particle.posX);
                    int drawY = (int)MathF.Round(particle.posY);

                    // Efeito de brilho (glow) ao redor da bolinha selecionada
                    if (particle == selectedParticle)
                    {
                        DrawCircle(drawX, drawY, particle.radius + 10f, Fade(particle.color, 0.25f));
                        DrawCircle(drawX, drawY, particle.radius + 6f, Fade(particle.color, 0.5f));
                        DrawCircle(drawX, drawY, particle.radius + 2.5f, Color.White);
                    }

                    DrawCircle(drawX, drawY, particle.radius, particle.color);

                    // Desenha seta indicando a direção e sentido do movimento
                    if (particle == selectedParticle && showDirection)
                    {
                        DrawDirectionArrow(particle, dt);
                    }
                }

                // Renderização da interface ImGui
                imgui.Begin(GetFrameTime());

                ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiCond.FirstUseEver);
                ImGui.SetNextWindowSize(new Vector2(285, 380), ImGuiCond.FirstUseEver);

                if (ImGui.Begin("Inspector - CollisionSIM"))
                {
                    // Garante que o painel não fique fora da tela caso o tamanho da janela tenha sido reduzido
                    Vector2 winPos = ImGui.GetWindowPos();
                    if (winPos.X > screenWidth - 60 || winPos.Y > screenHeight - 40 || winPos.X < 0 || winPos.Y < 0)
                    {
                        ImGui.SetWindowPos(new Vector2(
                            Math.Clamp(winPos.X, 0, Math.Max(0, screenWidth - 120)),
                            Math.Clamp(winPos.Y, 0, Math.Max(0, screenHeight - 60))
                        ));
                    }

                    // Controles de Simulação
                    ImGui.Text($"Esferas: {particles.Count} | dt: {dt:F4}");
                    if (ImGui.Button(isPaused ? "Continuar (Espaco)" : "Pausar (Espaco)", new Vector2(-1, 28)))
                    {
                        isPaused = !isPaused;
                    }

                    ImGui.Checkbox("Mostrar Seta de Direcao (D)", ref showDirection);
                    ImGui.Separator();

                    // Informações da Bolinha Selecionada
                    if (selectedParticle != null)
                    {
                        string velUnit = MathF.Abs(dt - 1f) < 1e-4f ? "px/f" : "px/s";
                        float maxVelSlider = MathF.Max(20f, config.avgSpeed > 0f ? config.avgSpeed * 2.5f : 20f / MathF.Max(dt, 0.001f));

                        ImGui.TextColored(new Vector4(1f, 0.9f, 0.2f, 1f), $"Bolinha Selecionada (#{selectedIndex})");
                        ImGui.Spacing();

                        float speed = MathF.Sqrt(selectedParticle.velX * selectedParticle.velX + selectedParticle.velY * selectedParticle.velY);
                        float angleDeg = MathF.Atan2(selectedParticle.velY, selectedParticle.velX) * (180f / MathF.PI);
                        float mass = selectedParticle.radius * selectedParticle.radius;

                        ImGui.Text($"Posicao X:  {selectedParticle.posX:F2} px");
                        ImGui.Text($"Posicao Y:  {selectedParticle.posY:F2} px");
                        ImGui.Text($"Vel X:      {selectedParticle.velX:F2} {velUnit}");
                        ImGui.Text($"Vel Y:      {selectedParticle.velY:F2} {velUnit}");
                        ImGui.Separator();

                        ImGui.TextColored(new Vector4(0.4f, 0.85f, 1f, 1f), $"Velocidade: {speed:F2} {velUnit}");
                        ImGui.TextColored(new Vector4(0.4f, 0.85f, 1f, 1f), $"Angulo:     {angleDeg:F1} graus");
                        ImGui.Text($"Raio:       {selectedParticle.radius:F1} px");
                        ImGui.Text($"Massa(r^2): {mass:F1}");

                        ImGui.Spacing();
                        ImGui.Separator();
                        ImGui.Text("Editar em Tempo Real:");

                        float vx = selectedParticle.velX;
                        float vy = selectedParticle.velY;
                        float r = selectedParticle.radius;
                        Vector3 col = new Vector3(
                            selectedParticle.color.R / 255f,
                            selectedParticle.color.G / 255f,
                            selectedParticle.color.B / 255f
                        );

                        if (ImGui.SliderFloat("Vel X", ref vx, -maxVelSlider, maxVelSlider)) selectedParticle.velX = vx;
                        if (ImGui.SliderFloat("Vel Y", ref vy, -maxVelSlider, maxVelSlider)) selectedParticle.velY = vy;
                        if (ImGui.SliderFloat("Raio", ref r, 3f, 80f)) selectedParticle.radius = r;
                        if (ImGui.ColorEdit3("Cor", ref col))
                        {
                            selectedParticle.color = new Color(
                                (byte)(col.X * 255f),
                                (byte)(col.Y * 255f),
                                (byte)(col.Z * 255f),
                                (byte)255
                            );
                        }

                        if (ImGui.Button("Deselecionar", new Vector2(-1, 24)))
                        {
                            selectedParticle = null;
                            selectedIndex = -1;
                        }
                    }
                    else
                    {
                        ImGui.TextDisabled("Nenhuma bolinha selecionada.");
                        ImGui.TextWrapped("Clique em uma bolinha na tela para ver e editar suas propriedades.");
                    }
                }
                ImGui.End();

                imgui.End();

                EndDrawing();
            }

            CloseWindow();
        }

        private static void DrawDirectionArrow(Particle p, float dt)
        {
            float speed = MathF.Sqrt(p.velX * p.velX + p.velY * p.velY);
            if (speed < 0.01f)
                return;

            float dirX = p.velX / speed;
            float dirY = p.velY / speed;

            // Comprimento da seta proporcional ao deslocamento por passo (speed * dt) + raio da bolinha
            float stepSpeed = speed * dt;
            float arrowLength = p.radius + 20f + stepSpeed * 4f;
            Vector2 start = new Vector2(p.posX, p.posY);
            Vector2 end = new Vector2(p.posX + dirX * arrowLength, p.posY + dirY * arrowLength);

            DrawLineEx(start, end, 2.5f, Color.Lime);

            // Pontas da seta
            float headLength = 10f;
            float headAngle = 0.45f; // ~25 graus em radianos
            float angle = MathF.Atan2(dirY, dirX);

            Vector2 leftWing = new Vector2(
                end.X - headLength * MathF.Cos(angle - headAngle),
                end.Y - headLength * MathF.Sin(angle - headAngle)
            );
            Vector2 rightWing = new Vector2(
                end.X - headLength * MathF.Cos(angle + headAngle),
                end.Y - headLength * MathF.Sin(angle + headAngle)
            );

            DrawLineEx(end, leftWing, 2.5f, Color.Lime);
            DrawLineEx(end, rightWing, 2.5f, Color.Lime);
        }
    }
}