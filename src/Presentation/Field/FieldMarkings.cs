using Godot;

namespace CyberDown.Gameplay
{
    public partial class FieldMarkings : Node2D
    {
        // Dimensiones jugables
        [Export] public float LeftBoundary { get; set; } = 14.0f;
        [Export] public float RightBoundary { get; set; } = 1266.0f;

        [Export] public float OpponentGoalLine { get; set; } = 200.0f;
        [Export] public float UnitsPerYard { get; set; } = 20.0f;
        [Export] public int FieldLengthYards { get; set; } = 100;

        // Grosor de las líneas
        [Export] public float MajorLineWidth { get; set; } = 4.0f;
        [Export] public float MinorLineWidth { get; set; } = 2.0f;
        [Export] public float SidelineWidth { get; set; } = 4.0f;

        // Hash marks
        [Export] public float HashLength { get; set; } = 18.0f;
        [Export] public float HashThickness { get; set; } = 3.0f;
        [Export] public float HashCenterOffset { get; set; } = 72.0f;

        // Colores
        [Export]
        public Color MajorLineColor { get; set; } =
            new Color("#87B8B1");

        [Export]
        public Color MinorLineColor { get; set; } =
            new Color("#628C85");

        [Export]
        public Color HashColor { get; set; } =
            new Color("#719B94");

        [Export]
        public Color SidelineColor { get; set; } =
            new Color("#A3CBC5");

        public override void _Draw()
        {
            float fieldWidth = RightBoundary - LeftBoundary;

            float fieldLength =
                FieldLengthYards * UnitsPerYard;

            float centerX =
                (LeftBoundary + RightBoundary) / 2.0f;

            // Dibujar límites laterales
            DrawRect(
                new Rect2(
                    LeftBoundary,
                    OpponentGoalLine,
                    SidelineWidth,
                    fieldLength
                ),
                SidelineColor
            );

            DrawRect(
                new Rect2(
                    RightBoundary - SidelineWidth,
                    OpponentGoalLine,
                    SidelineWidth,
                    fieldLength
                ),
                SidelineColor
            );

            // Recorrer todas las yardas interiores
            for (int yard = 1; yard < FieldLengthYards; yard++)
            {
                float y =
                    OpponentGoalLine + yard * UnitsPerYard;

                // Línea principal cada 10 yardas
                if (yard % 10 == 0)
                {
                    DrawRect(
                        new Rect2(
                            LeftBoundary,
                            y - MajorLineWidth / 2.0f,
                            fieldWidth,
                            MajorLineWidth
                        ),
                        MajorLineColor
                    );
                }

                // Línea secundaria cada 5 yardas
                else if (yard % 5 == 0)
                {
                    DrawRect(
                        new Rect2(
                            LeftBoundary,
                            y - MinorLineWidth / 2.0f,
                            fieldWidth,
                            MinorLineWidth
                        ),
                        MinorLineColor
                    );
                }

                // Marcas pequeñas de cada yarda
                else
                {
                    DrawHash(LeftBoundary + 8.0f, y);

                    DrawHash(
                        RightBoundary - HashLength - 8.0f,
                        y
                    );

                    DrawHash(
                        centerX - HashCenterOffset -
                        HashLength / 2.0f,
                        y
                    );

                    DrawHash(
                        centerX + HashCenterOffset -
                        HashLength / 2.0f,
                        y
                    );
                }
            }
        }

        private void DrawHash(float x, float y)
        {
            DrawRect(
                new Rect2(
                    x,
                    y - HashThickness / 2.0f,
                    HashLength,
                    HashThickness
                ),
                HashColor
            );
        }
    }
}
