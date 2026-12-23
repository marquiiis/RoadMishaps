namespace RoadMishaps
{
    public static class SceneTemplates
    {
        public const int MaxSlots = 4;

        // vagas por tipo de rua e por servico: frente, lado e angulo
        private static readonly SceneSlot[][][] Slots =
        {
            new[]
            {
                new[] { S(-6.3f, 0.3f, 45f), S(3.7f, -3.2f, 0f), S(13.2f, 1.3f, 45f), S(-14.8f, 3.3f, 0f) },
                new[] { S(-21.8f, -0.2f, 0f), S(-14.8f, -3.2f, 0f), S(16.7f, -1.7f, 30f), S(24.2f, -0.7f, -30f) },
                new[] { S(-31.3f, 1.8f, -45f), S(-26.3f, -3.2f, 0f), S(26.2f, 3.3f, 0f), S(-24.3f, 3.3f, 0f) }
            },
            new[]
            {
                new[] { S(-6.3f, 1.6f, 45f), S(11.2f, -0.4f, 0f), S(14.2f, 3.1f, 0f), S(21.7f, 1.1f, 45f) },
                new[] { S(-9.8f, -4.9f, 0f), S(7.2f, -4.9f, 0f), S(-19.3f, 3.1f, 0f), S(-14.8f, 0.6f, 30f) },
                new[] { S(-33.3f, 1.6f, -45f), S(26.7f, 0.1f, 45f), S(23.7f, -4.9f, 0f), S(-24.3f, -5.4f, 0f) }
            },
            new[]
            {
                new[] { S(-15.8f, -3.2f, 0f), S(-8.3f, -1.2f, -45f), S(2.2f, -3.2f, 0f), S(12.7f, -1.7f, 45f) },
                new[] { S(-25.3f, 0.3f, 0f), S(-18.3f, 0.3f, 0f), S(23.2f, 0.3f, 0f), S(20.7f, -3.2f, 0f) },
                new[] { S(-33.3f, 0.3f, -15f), S(30.2f, -0.2f, 15f), S(-24.8f, -3.2f, 0f), S(28.2f, -3.2f, 0f) }
            },
            new[]
            {
                new[] { S(-11.3f, 3.0f, 0f), S(-10.3f, 0f, 0f), S(15.2f, 2.0f, -45f), S(9.2f, -1.0f, 0f) },
                new[] { S(-25.8f, 3.5f, 0f), S(24.2f, 3.5f, 0f), S(23.7f, 0f, 0f), S(-18.3f, 1.5f, -60f) },
                new[] { S(-33.8f, 2.0f, -45f), S(34.2f, 2.5f, -60f), S(-26.3f, -0.5f, 0f), S(29.7f, 0f, 0f) }
            }
        };

        public static int Count(SceneShape shape, ServiceKind kind)
        {
            return Slots[(int)shape][(int)kind].Length;
        }

        public static SceneSlot Get(SceneShape shape, ServiceKind kind, int index)
        {
            return Slots[(int)shape][(int)kind][index];
        }

        public static float RearExtent(SceneShape shape, ServiceKind kind, int vehicles)
        {
            float rear = 0f;
            SceneSlot[] list = Slots[(int)shape][(int)kind];
            for (int i = 0; i < vehicles && i < list.Length; i++)
            {
                if (-list[i].Forward > rear)
                {
                    rear = -list[i].Forward;
                }
            }
            return rear;
        }

        public static float FrontExtent(SceneShape shape, ServiceKind kind, int vehicles)
        {
            float front = 0f;
            SceneSlot[] list = Slots[(int)shape][(int)kind];
            for (int i = 0; i < vehicles && i < list.Length; i++)
            {
                if (list[i].Forward > front)
                {
                    front = list[i].Forward;
                }
            }
            return front;
        }

        private static SceneSlot S(float forward, float side, float angle)
        {
            return new SceneSlot(forward, side, angle);
        }
    }
}
