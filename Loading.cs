using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Assets;

namespace Loading
{
    public class Loader
    {
        public static SimulationConfig LoadConfig(string[] args)
        {
            string filePath = "config.json";

            // Verifica se o primeiro argumento é um arquivo JSON
            int startArg = 0;
            if (args.Length > 0 && !args[0].StartsWith("-"))
            {
                filePath = args[0];
                startArg = 1;
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Arquivo de configuração não encontrado: {filePath}");
            }

            string jsonContent = File.ReadAllText(filePath);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            SimulationConfig config = JsonSerializer.Deserialize<SimulationConfig>(jsonContent, options) ?? new SimulationConfig();

            // Permite sobrescrever parâmetros via linha de comando (ex: --n 20 --speed 250 --dt 0.016 --width 1000 --height 600)
            for (int i = startArg; i < args.Length - 1; i++)
            {
                string flag = args[i].ToLowerInvariant();
                string val = args[i + 1];

                switch (flag)
                {
                    case "--n":
                    case "--numparticles":
                        config.numParticles = int.Parse(val, CultureInfo.InvariantCulture);
                        config.particles.Clear();
                        i++;
                        break;
                    case "--speed":
                    case "--avgspeed":
                        config.avgSpeed = float.Parse(val, CultureInfo.InvariantCulture);
                        i++;
                        break;
                    case "--dt":
                        config.dt = float.Parse(val, CultureInfo.InvariantCulture);
                        i++;
                        break;
                    case "--radius":
                        config.radius = float.Parse(val, CultureInfo.InvariantCulture);
                        i++;
                        break;
                    case "--width":
                        config.screenWidth = int.Parse(val, CultureInfo.InvariantCulture);
                        i++;
                        break;
                    case "--height":
                        config.screenHeight = int.Parse(val, CultureInfo.InvariantCulture);
                        i++;
                        break;
                }
            }

            InitializeRandomParticles(config);
            return config;
        }

        private static void InitializeRandomParticles(SimulationConfig config)
        {
            // Se numParticles foi informado (no JSON ou CLI), gera as esferas faltantes na lista
            while (config.particles.Count < config.numParticles)
            {
                Particle p = new Particle
                {
                    radius = config.radius > 0f ? config.radius : 14.0f
                };
                config.particles.Add(p);
            }

            float baseSpeed = config.avgSpeed > 0f ? config.avgSpeed : 200.0f;
            const int maxAttempts = 200;

            for (int i = 0; i < config.particles.Count; i++)
            {
                Particle p = config.particles[i];
                if (p.radius <= 0f)
                {
                    p.radius = config.radius > 0f ? config.radius : 14.0f;
                }

                // 1. Gera velocidade aleatória (módulo em torno de avgSpeed e direção 0..2pi) se não foi definida no JSON
                if (float.IsNaN(p.velX) || float.IsNaN(p.velY))
                {
                    float speed = baseSpeed * (0.5f + Random.Shared.NextSingle()); // Média exata = baseSpeed
                    float angle = Random.Shared.NextSingle() * MathF.PI * 2f;

                    if (float.IsNaN(p.velX)) p.velX = MathF.Cos(angle) * speed;
                    if (float.IsNaN(p.velY)) p.velY = MathF.Sin(angle) * speed;
                }

                // 2. Gera posição aleatória sem sobreposição se não foi definida no JSON
                bool missingX = float.IsNaN(p.posX);
                bool missingY = float.IsNaN(p.posY);

                if (!missingX && !missingY)
                    continue;

                float minX = MathF.Min(p.radius, config.screenWidth * 0.5f);
                float maxX = MathF.Max(minX, config.screenWidth - p.radius);
                float minY = MathF.Min(p.radius, config.screenHeight * 0.5f);
                float maxY = MathF.Max(minY, config.screenHeight - p.radius);

                for (int attempt = 0; attempt < maxAttempts; attempt++)
                {
                    float candidateX = missingX
                        ? minX + Random.Shared.NextSingle() * (maxX - minX)
                        : p.posX;
                    float candidateY = missingY
                        ? minY + Random.Shared.NextSingle() * (maxY - minY)
                        : p.posY;

                    bool overlaps = false;
                    for (int j = 0; j < config.particles.Count; j++)
                    {
                        if (i == j) continue;
                        Particle other = config.particles[j];
                        if (float.IsNaN(other.posX) || float.IsNaN(other.posY)) continue;

                        float dx = candidateX - other.posX;
                        float dy = candidateY - other.posY;
                        float minDist = p.radius + other.radius + 2f;
                        if (dx * dx + dy * dy < minDist * minDist)
                        {
                            overlaps = true;
                            break;
                        }
                    }

                    p.posX = candidateX;
                    p.posY = candidateY;

                    if (!overlaps)
                        break;
                }
            }
        }
    }
}