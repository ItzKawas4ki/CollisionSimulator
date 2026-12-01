using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Assets;

namespace Loading
{
    public class Loader
    {
        private static string ResolveConfigPath(string filePath)
        {
            if (File.Exists(filePath))
                return filePath;

            // Tenta localizar na pasta do executável ou pastas acima (útil ao rodar direto de bin/Debug/...)
            string baseDir = AppContext.BaseDirectory;
            string candidate = Path.Combine(baseDir, filePath);
            if (File.Exists(candidate))
                return candidate;

            DirectoryInfo? dir = new DirectoryInfo(baseDir);
            for (int depth = 0; depth < 4 && dir?.Parent != null; depth++)
            {
                dir = dir.Parent;
                candidate = Path.Combine(dir.FullName, filePath);
                if (File.Exists(candidate))
                    return candidate;
            }

            throw new FileNotFoundException($"Arquivo de configuração não encontrado: {filePath}");
        }

        private static float ParseFloatFlexible(string value)
        {
            string normalized = value.Trim().Replace(',', '.');
            return float.Parse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public static SimulationConfig LoadRawConfig(string[] args)
        {
            string filePath = "config.json";

            // Verifica se o primeiro argumento é um arquivo JSON
            int startArg = 0;
            if (args.Length > 0 && !args[0].StartsWith("-"))
            {
                filePath = args[0];
                startArg = 1;
            }

            string resolvedPath = ResolveConfigPath(filePath);
            string jsonContent = File.ReadAllText(resolvedPath);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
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
                        config.avgSpeed = ParseFloatFlexible(val);
                        i++;
                        break;
                    case "--dt":
                        config.dt = ParseFloatFlexible(val);
                        i++;
                        break;
                    case "--radius":
                        config.radius = ParseFloatFlexible(val);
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

            if (!float.IsFinite(config.dt) || config.dt < 0f)
                config.dt = 0.016f;

            if (!float.IsFinite(config.avgSpeed) || config.avgSpeed < 0f)
                config.avgSpeed = 200.0f;

            if (config.numParticles < 0)
                config.numParticles = 0;

            return config;
        }

        public static SimulationConfig LoadConfig(string[] args)
        {
            SimulationConfig config = LoadRawConfig(args);
            InitializeRandomParticles(config);
            return config;
        }

        public static void InitializeRandomParticles(SimulationConfig config)
        {
            float maxAllowedRadius = MathF.Max(4f, MathF.Min(config.screenWidth, config.screenHeight) * 0.45f);
            float defaultRadius = config.radius > 0f ? Math.Clamp(config.radius, 2f, maxAllowedRadius) : 14.0f;

            // Se numParticles foi informado (no JSON ou CLI), gera as esferas faltantes na lista
            while (config.particles.Count < config.numParticles)
            {
                Particle p = new Particle
                {
                    radius = defaultRadius
                };
                config.particles.Add(p);
            }

            float baseSpeed = config.avgSpeed > 0f ? config.avgSpeed : 200.0f;
            int maxAttempts = config.particles.Count > 300 ? 25 : 150;

            for (int i = 0; i < config.particles.Count; i++)
            {
                Particle p = config.particles[i];
                p.radius = p.radius > 0f ? Math.Clamp(p.radius, 2f, maxAllowedRadius) : defaultRadius;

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
                {
                    p.posX = Math.Clamp(p.posX, p.radius, MathF.Max(p.radius, config.screenWidth - p.radius));
                    p.posY = Math.Clamp(p.posY, p.radius, MathF.Max(p.radius, config.screenHeight - p.radius));
                    continue;
                }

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
                    for (int j = 0; j < i; j++)
                    {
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