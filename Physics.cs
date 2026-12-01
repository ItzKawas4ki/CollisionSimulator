using System;
using Assets;

namespace Physics
{
    public class PhysicsEngine
    {
        public static void MoveParticles(List<Particle> particles, float dt)
        {
            foreach (Particle particle in particles)
            {
                particle.posX += particle.velX * dt;
                particle.posY += particle.velY * dt;
            }
        }

        public static void wallCollision(List<Particle> particles, int screenWidth, int screenHeight)
        {
            foreach (Particle particle in particles)
            {
                float minX = MathF.Min(particle.radius, screenWidth * 0.5f);
                float maxX = MathF.Max(minX, screenWidth - particle.radius);
                float minY = MathF.Min(particle.radius, screenHeight * 0.5f);
                float maxY = MathF.Max(minY, screenHeight - particle.radius);

                if (particle.posX - particle.radius <= 0 || particle.posX + particle.radius >= screenWidth)
                {
                    particle.velX = -particle.velX;
                    particle.posX = Math.Clamp(particle.posX, minX, maxX);
                }

                if (particle.posY - particle.radius <= 0 || particle.posY + particle.radius >= screenHeight)
                {
                    particle.velY = -particle.velY;
                    particle.posY = Math.Clamp(particle.posY, minY, maxY);
                }
            }
        }

        public static void ParticleCollision(List<Particle> particles)
        {
            for (int i = 0; i < particles.Count; i++)
            {
                for (int j = i + 1; j < particles.Count; j++)
                {
                    Particle p1 = particles[i];
                    Particle p2 = particles[j];

                    float dx = p2.posX - p1.posX;
                    float dy = p2.posY - p1.posY;
                    float distance = MathF.Sqrt(dx * dx + dy * dy);
                    float minDistance = p1.radius + p2.radius;

                    if (distance < minDistance)
                    {
                        // Evita divisão por zero caso duas partículas nasçam exatamente no mesmo ponto
                        if (distance == 0f)
                        {
                            dx = 1f;
                            dy = 0f;
                            distance = 1f;
                        }

                        // Vetor normal unitário na direção da colisão
                        float nx = dx / distance;
                        float ny = dy / distance;

                        // Massas proporcionais à área do círculo (m ~ r²)
                        float m1 = p1.radius * p1.radius;
                        float m2 = p2.radius * p2.radius;
                        float totalMass = m1 + m2;

                        // 1. Correção de posição (evita que as bolinhas fiquem presas uma dentro da outra)
                        float overlap = minDistance - distance;
                        p1.posX -= overlap * (m2 / totalMass) * nx;
                        p1.posY -= overlap * (m2 / totalMass) * ny;
                        p2.posX += overlap * (m1 / totalMass) * nx;
                        p2.posY += overlap * (m1 / totalMass) * ny;

                        // 2. Resolução da velocidade (Colisão Elástica 2D)
                        float rvx = p2.velX - p1.velX;
                        float rvy = p2.velY - p1.velY;

                        // Velocidade relativa projetada na normal
                        float velAlongNormal = rvx * nx + rvy * ny;

                        // Se já estão se afastando, não aplica impulso novamente
                        if (velAlongNormal > 0)
                            continue;

                        // Coeficiente de restituição (e = 1.0 para colisão perfeitamente elástica)
                        float e = 1.0f;
                        float impulse = -(1f + e) * velAlongNormal / (1f / m1 + 1f / m2);

                        float impulseX = impulse * nx;
                        float impulseY = impulse * ny;

                        p1.velX -= impulseX / m1;
                        p1.velY -= impulseY / m1;
                        p2.velX += impulseX / m2;
                        p2.velY += impulseY / m2;
                    }
                }
            }
        }
    }
}