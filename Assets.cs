using System;
using System.Text.Json.Serialization;
using Raylib_cs;

namespace Assets
{
    public class SimulationConfig
    {
        public int screenWidth { get; set; } = 900;
        public int screenHeight { get; set; } = 500;
        public int numParticles { get; set; } = 0;
        public float avgSpeed { get; set; } = 0f;
        public float dt { get; set; } = 1.0f;
        public float radius { get; set; } = 14.0f;
        public List<Particle> particles { get; set; } = new List<Particle>();
    }

    public class Particle
    {
        public float posX { get; set; } = float.NaN;
        public float posY { get; set; } = float.NaN;
        public float velX { get; set; } = float.NaN;
        public float velY { get; set; } = float.NaN;
        public float radius { get; set; } = 14.0f;

        [JsonIgnore]
        public Color color { get; set; } = GenerateRandomColor();

        public Particle() { }

        public Particle(float x, float y, float vx, float vy, float r)
        {
            posX = x;
            posY = y;
            velX = vx;
            velY = vy;
            radius = r;
            color = GenerateRandomColor();
        }

        public static Color GenerateRandomColor()
        {
            // Usa HSV com saturação e brilho altos para garantir cores vibrantes e visíveis no fundo preto
            float hue = Random.Shared.NextSingle() * 360f;
            float saturation = 0.65f + Random.Shared.NextSingle() * 0.35f;
            float value = 0.85f + Random.Shared.NextSingle() * 0.15f;
            return Raylib.ColorFromHSV(hue, saturation, value);
        }
    }
}