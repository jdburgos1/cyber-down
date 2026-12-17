using System;
using CyberDown.Domain.Field;

namespace CyberDown.Rules
{
    public enum PlayOutcomeType
    {
        FirstDown,
        YardsGainedOrLost,
        IncompletePass,
        Touchdown,
        TurnoverOnDowns
    }

    public class PlayResult
    {
        public PlayOutcomeType Outcome { get; set; }
        public int YardsDelta { get; set; }
        public string Message { get; set; }
    }

    public class GameRulesEngine
    {
        public bool IsPatAttempt { get; set; } = false;
        public int PatPointsValue { get; set; } = 1; // 1 para patada, 2 para jugada ofensiva

        private const int FirstDownDistanceYards = 10;
        private const int RestartYardLine = 20;

        public FieldGeometry Field { get; }

        // Estado deportivo del partido
        public int Quarter { get; private set; } = 1;
        public float QuarterTimeRemaining { get; private set; } = 180.0f; // 3 minutos por cuarto (estilo arcade)
        public int HomeScore { get; private set; } = 0;
        public int AwayScore { get; private set; } = 0;

        // Estado de la serie ofensiva (Down & Distance)
        public int CurrentDown { get; private set; } = 1;
        public float LineOfScrimmageY { get; private set; }
        public float FirstDownLineY { get; private set; }


        public GameRulesEngine(FieldGeometry field, float startingYardLine = 10f)
        {
            Field = field ?? throw new ArgumentNullException(nameof(field));
            ResetDrive(Field.YardLineFromOwnGoal(startingYardLine));
        }


        public void ResetDrive(float scrimmageY)
        {
            CurrentDown = 1;
            LineOfScrimmageY = scrimmageY;
            FirstDownLineY = Math.Max(Field.OpponentGoalLineY, LineOfScrimmageY - Field.YardsToUnits(FirstDownDistanceYards));
        }


        public void TickClock(float deltaSeconds)
        {
            if (QuarterTimeRemaining > 0)
            {
                QuarterTimeRemaining = Math.Max(0, QuarterTimeRemaining - deltaSeconds);
            }
        }


        // Calcula cuántas yardas faltan para el First Down (o Goal si está cerca de anotar)
        public int GetYardsToGo()
        {
            float pixelsRemaining = LineOfScrimmageY - FirstDownLineY;
            return Math.Max(1, (int)Math.Round(Field.UnitsToYards(pixelsRemaining)));
        }


        // Indica en qué yarda del campo estamos (0 a 100)
        public int GetFieldYardLine()
        {
            return Math.Clamp(
                (int)Math.Round(Field.YardsFromOwnGoal(LineOfScrimmageY)),
                0, Field.LengthYards);
        }


        // Evalúa el resultado al terminar una jugada
        public PlayResult ResolvePlay(float ballEndY, bool isIncompletePass)
        {
            // Caso 1: Pase incompleto
            if (isIncompletePass)
            {
                if (IsPatAttempt)
                {
                    IsPatAttempt = false;
                    ResetDrive(Field.YardLineFromOwnGoal(RestartYardLine));
                    return new PlayResult
                    {
                        Outcome = PlayOutcomeType.TurnoverOnDowns,
                        YardsDelta = 0,
                        Message = $"¡CONVERSIÓN DE {PatPointsValue} PUNTOS FALLADA! | Marcador: {HomeScore} - {AwayScore}"
                    };
                }

                return AdvanceDown(LineOfScrimmageY, 0, true);
            }

            // Calculamos yardas ganadas (en Godot Y hacia arriba es negativo, así que restamos)
            int yardsGained = (int)Math.Round(Field.UnitsToYards(LineOfScrimmageY - ballEndY));

            // Caso 2: ¡TOUCHDOWN! (o Conversión de 2 puntos exitosa)
            if (ballEndY <= Field.OpponentGoalLineY)
            {
                if (IsPatAttempt)
                {
                    HomeScore += PatPointsValue; // Suma +2 si anotó en conversión
                    IsPatAttempt = false;
                    ResetDrive(Field.YardLineFromOwnGoal(RestartYardLine));
                    return new PlayResult
                    {
                        Outcome = PlayOutcomeType.Touchdown,
                        YardsDelta = yardsGained,
                        Message = $"¡CONVERSIÓN DE {PatPointsValue} PUNTOS EXITOSA! | Marcador: {HomeScore} - {AwayScore}"
                    };
                }

                HomeScore += 6; // Touchdown vale 6 puntos; el HUD abrirá la elección +1 o +2
                return new PlayResult
                {
                    Outcome = PlayOutcomeType.Touchdown,
                    YardsDelta = yardsGained,
                    Message = $"¡TOUCHDOWN! (+6 pts) | Elige Punto Extra (+1) o Conversión (+2)"
                };


            }

            // Caso 3: ¿Logró avanzar hasta o más allá de la línea amarilla de First Down?
            if (ballEndY <= FirstDownLineY)
            {
                CurrentDown = 1;
                LineOfScrimmageY = ballEndY;
                FirstDownLineY = Math.Max(Field.OpponentGoalLineY, LineOfScrimmageY - Field.YardsToUnits(FirstDownDistanceYards));

                return new PlayResult
                {
                    Outcome = PlayOutcomeType.FirstDown,
                    YardsDelta = yardsGained,
                    Message = $"¡FIRST DOWN! (+{yardsGained} yds) -> 1st & {FormatDistance()} en yarda {GetFieldYardLine()}"
                };
            }

            // Caso 4: Avance parcial o retroceso sin llegar al First Down
            return AdvanceDown(ballEndY, yardsGained, false);

            if (IsPatAttempt)
            {
                IsPatAttempt = false;
                ResetDrive(Field.YardLineFromOwnGoal(RestartYardLine));
                return new PlayResult
                {
                    Outcome = PlayOutcomeType.TurnoverOnDowns,
                    YardsDelta = yardsGained,
                    Message = $"¡CONVERSIÓN DE {PatPointsValue} PUNTOS FALLADA! | Marcador: {HomeScore} - {AwayScore}"
                };
            }
        }

        private PlayResult AdvanceDown(float newScrimmageY, int yardsGained, bool wasIncomplete)
        {
            LineOfScrimmageY = newScrimmageY;
            CurrentDown++;

            // Si fallamos en 4ta oportunidad, perdemos la posesión (Turnover on Downs)
            if (CurrentDown > 4)
            {
                ResetDrive(Field.YardLineFromOwnGoal(RestartYardLine));
                return new PlayResult
                {
                    Outcome = PlayOutcomeType.TurnoverOnDowns,
                    YardsDelta = yardsGained,
                    Message = "4th Down fallido: ¡CAMBIO DE POSESIÓN! Reiniciando serie en yarda 20."
                };
            }

            string prefix = wasIncomplete ? "Pase incompleto" : $"Avance de {yardsGained} yds";
            return new PlayResult
            {
                Outcome = PlayOutcomeType.YardsGainedOrLost,
                YardsDelta = yardsGained,
                Message = $"{prefix} -> {FormatDown(CurrentDown)} & {FormatDistance()} (Yarda {GetFieldYardLine()})"
            };
        }

        public string GetSituationSummary()
        {
            int mins = (int)(QuarterTimeRemaining / 60);
            int secs = (int)(QuarterTimeRemaining % 60);
            return $"Q{Quarter} [{mins:00}:{secs:00}] | {FormatDown(CurrentDown)} & {FormatDistance()} | Yarda {GetFieldYardLine()} | Pts: {HomeScore}-{AwayScore}";
        }

        private string FormatDown(int down) => down switch
        {
            1 => "1st",
            2 => "2nd",
            3 => "3rd",
            4 => "4th",
            _ => $"{down}th"
        };


        private string FormatDistance()
        {
            if (FirstDownLineY <= Field.OpponentGoalLineY)
                return "Goal";

            return GetYardsToGo().ToString();
        }


        public PlayResult ResolveFieldGoal(bool isGood)
        {
            int pointsAwarded = IsPatAttempt ? PatPointsValue : 3;
            string kickName = IsPatAttempt ? "PUNTO EXTRA" : "FIELD GOAL";
            IsPatAttempt = false;

            if (isGood)
            {
                HomeScore += pointsAwarded;
                ResetDrive(Field.YardLineFromOwnGoal(RestartYardLine));
                return new PlayResult
                {
                    Outcome = PlayOutcomeType.Touchdown,
                    YardsDelta = 0,
                    Message = $"¡{kickName} BUENO! (+{pointsAwarded} pts) | Marcador: {HomeScore} - {AwayScore}"
                };
            }

            ResetDrive(Field.YardLineFromOwnGoal(RestartYardLine));
            return new PlayResult
            {
                Outcome = PlayOutcomeType.TurnoverOnDowns,
                YardsDelta = 0,
                Message = $"¡{kickName} FALLADO! | Marcador: {HomeScore} - {AwayScore}"
            };
        }

        public bool AdvanceQuarterIfExpired()
        {
            if (QuarterTimeRemaining > 0.0f) return false;

            if (Quarter < 4)
            {
                Quarter++;
                QuarterTimeRemaining = 180.0f; // Reinicia 3 minutos para el siguiente cuarto
                return true;
            }

            return false; // Ya terminó el Q4 (Fin del partido)
        }

        public bool IsGameOver => Quarter >= 4 && QuarterTimeRemaining <= 0.0f;
    }
}