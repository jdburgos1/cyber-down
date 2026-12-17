using System;

namespace CyberDown.Domain.Field
{
    // Immutable, engine-independent geometry. World Y increases toward our goal.
    public sealed class FieldGeometry
    {
        public float UnitsPerYard { get; }
        public float WidthYards { get; }
        public int LengthYards { get; }
        public float EndZoneDepthYards { get; }
        public float LeftBoundary { get; }

        public float PlayableWidth => YardsToUnits(WidthYards);
        public float PlayableLength => YardsToUnits(LengthYards);
        public float RightBoundary => LeftBoundary + PlayableWidth;
        public float CenterX => LeftBoundary + PlayableWidth / 2f;
        public float OpponentGoalLineY => YardsToUnits(EndZoneDepthYards);
        public float OwnGoalLineY => OpponentGoalLineY + PlayableLength;
        public float TotalLength => PlayableLength + 2f * YardsToUnits(EndZoneDepthYards);

        public FieldGeometry(
            float unitsPerYard = 20f,
            float widthYards = 62.6f,
            int lengthYards = 100,
            float endZoneDepthYards = 10f,
            float leftBoundary = 14f)
        {
            EnsurePositive(unitsPerYard, nameof(unitsPerYard));
            EnsurePositive(widthYards, nameof(widthYards));
            EnsurePositive(endZoneDepthYards, nameof(endZoneDepthYards));
            if (lengthYards <= 0)
                throw new ArgumentOutOfRangeException(nameof(lengthYards));
            if (!float.IsFinite(leftBoundary))
                throw new ArgumentOutOfRangeException(nameof(leftBoundary));

            UnitsPerYard = unitsPerYard;
            WidthYards = widthYards;
            LengthYards = lengthYards;
            EndZoneDepthYards = endZoneDepthYards;
            LeftBoundary = leftBoundary;
        }

        public float YardsToUnits(float yards) => yards * UnitsPerYard;
        public float UnitsToYards(float units) => units / UnitsPerYard;

        public float YardLineFromOwnGoal(float yards) =>
            OwnGoalLineY - YardsToUnits(yards);

        public float YardLineFromOpponentGoal(float yards) =>
            OpponentGoalLineY + YardsToUnits(yards);

        public float YardsFromOwnGoal(float worldY) =>
            UnitsToYards(OwnGoalLineY - worldY);

        public bool IsOutsideSidelines(float worldX) =>
            worldX <= LeftBoundary || worldX >= RightBoundary;

        private static void EnsurePositive(float value, string parameterName)
        {
            if (!float.IsFinite(value) || value <= 0f)
                throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
