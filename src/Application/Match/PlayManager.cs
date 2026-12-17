using Godot;
using System.Collections.Generic;
using System.Linq;
using CyberDown.Rules;
using CyberDown.Domain.Field;
using CyberDown.Players;
using CyberDown.Playbook;

namespace CyberDown.Gameplay
{
    public enum PlayState
    {
        PreSnap,
        Kickoff,
        InPlay,
        BallCaught,
        PlayDead
    }

    public partial class PlayManager : Node
    {
        public static PlayManager Instance { get; private set; }
        public PlayState CurrentState { get; private set; } = PlayState.PreSnap;
        public GameRulesEngine Rules { get; private set; }

        [Export] public Node2D QuarterbackNode { get; set; }
        [Export] public Godot.Collections.Array<WideReceiverController> Receivers { get; set; } = new();
        [Export] public Godot.Collections.Array<DefenderController> Defenders { get; set; } = new();
        [Export] public Camera2D MainCamera { get; set; }
        [Export] public CyberDown.UI.HudController Hud { get; set; }
        [Export] public ColorRect LineOfScrimmageVisual { get; set; }
        [Export] public ColorRect FirstDownLineVisual { get; set; }
        [Export] public SpecialTeamsController SpecialTeams { get; set; }

        private Node2D _cameraTarget;
        private Node2D _activeBallCarrier;
        private float _furthestBallY;

        private List<PlayDefinition> _playbook = new();
        private int _selectedPlayIndex = 0;

        private const float QbOffsetYards = 4f;
        private const float DefenderOffsetYards = -9f;

        public Node2D ActiveBallCarrier => _activeBallCarrier;

        private float _autoResetTimer = 0.0f;
        private bool _waitingForPatChoice = false;
        private bool _kickoffPendingAfterScore = false;


        public override void _EnterTree()
        {
            Instance = this;
            Rules = new GameRulesEngine(new FieldGeometry());
            _playbook = PlaybookRepository.LoadPlays();
        }


        public override void _Ready()
        {
            if (Hud != null)
            {
                Hud.OnPlaySelected += SelectPlay;
                Hud.OnSnapRequested += () => { if (CurrentState == PlayState.PreSnap) StartSnap(); };
                Hud.OnFieldGoalRequested += () => { if (CurrentState == PlayState.PreSnap) StartFieldGoal(); };
                Hud.OnExtraPointKickRequested += SetupExtraPointKick;
                Hud.OnTwoPointConversionRequested += SetupTwoPointConversion;
            }
        }


        public override void _Process(double delta)
        {
            float dt = (float)delta;

            // 1. La cámara siempre sigue al jugador activo (QB o Receptor con balón)
            if (MainCamera != null && _cameraTarget != null)
            {
                MainCamera.GlobalPosition = _cameraTarget.GlobalPosition;
            }

            // 2. Reloj y avance solo cuando la jugada está viva
            if (CurrentState == PlayState.InPlay || CurrentState == PlayState.BallCaught)
            {
                Rules.TickClock(dt);
                RefreshHud(); // Mantiene vivo el reloj y ocultos los botones Pre-Snap

                Node2D carrier = (CurrentState == PlayState.BallCaught && _activeBallCarrier != null)
                    ? _activeBallCarrier
                    : QuarterbackNode;

                if (carrier != null)
                {
                    if (carrier.GlobalPosition.Y < _furthestBallY)
                        _furthestBallY = carrier.GlobalPosition.Y;

                    if (_furthestBallY <= Rules.Field.OpponentGoalLineY)
                    {
                        EndPlay("Touchdown", isIncomplete: false);
                        return;
                    }

                    if (Rules.Field.IsOutsideSidelines(carrier.GlobalPosition.X))
                    {
                        EndPlay("Fuera de banda (Out of Bounds)", isIncomplete: false);
                    }
                }
            }

            // Auto-alinear la siguiente jugada 2 segundos después de terminar (si no estamos eligiendo +1/+2)
            if (CurrentState == PlayState.PlayDead && !_waitingForPatChoice && _autoResetTimer > 0.0f)
            {
                _autoResetTimer -= dt;
                if (_autoResetTimer <= 0.0f)
                {
                    if (Rules.IsGameOver)
                    {
                        RefreshHud($"¡FIN DEL PARTIDO! Marcador Final: LOCAL {Rules.HomeScore} - {Rules.AwayScore} CPU");
                        return;
                    }

                    bool newQuarterStarted = Rules.AdvanceQuarterIfExpired();

                    if (_kickoffPendingAfterScore)
                    {
                        _kickoffPendingAfterScore = false;
                        StartKickoff(); // Lleva automáticamente a la patada inicial tras anotar
                        RefreshHud("KICKOFF: Presiona [ESPACIO] para dirección y luego potencia");
                    }
                    else
                    {
                        ResetPlay();
                        if (newQuarterStarted)
                            Hud?.ShowBanner($"¡INICIO DEL CUARTO {Rules.Quarter}! Elige jugada y presiona SNAP");
                    }
                }
            }
        }


        public override void _Input(InputEvent @event)
        {
            // 1. Acción abstracta de Snap (funciona tanto con tecla Espacio como con el botón táctil)
            if (CurrentState == PlayState.PreSnap && @event.IsActionPressed("snap_ball"))
            {
                StartSnap();
                return;
            }

            // 2. Atajos de teclado en PC
            if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
                return;

            if (CurrentState == PlayState.PreSnap)
            {
                if (keyEvent.Keycode == Key.Key1) SelectPlay(0);
                else if (keyEvent.Keycode == Key.Key2) SelectPlay(1);
                else if (keyEvent.Keycode == Key.Key3) SelectPlay(2);
                else if (keyEvent.Keycode == Key.K) StartKickoff();
                else if (keyEvent.Keycode == Key.G) StartFieldGoal();
                else if (keyEvent.Keycode == Key.Space) StartSnap();
            }
            else if (CurrentState == PlayState.PlayDead && keyEvent.Keycode == Key.R)
            {
                ResetPlay();
            }
        }


        public void SelectPlay(int index)
        {
            if (index < 0 || index >= _playbook.Count) return;
            _selectedPlayIndex = index;
            ApplyPlayFormation();
            ResetPlay();
            GD.Print($"JUGADA SELECCIONADA: {_playbook[_selectedPlayIndex].Name}");
        }


        public void StartSnap()
        {
            CurrentState = PlayState.InPlay;
            _activeBallCarrier = QuarterbackNode;
            _furthestBallY = Rules.LineOfScrimmageY;
            RefreshHud("¡SNAP! Jugada en marcha");
        }

       
        public void TriggerPrimaryAction()
        {
            if (CurrentState == PlayState.PreSnap)
            {
                StartSnap();
            }
            else if (CurrentState == PlayState.Kickoff && SpecialTeams != null)
            {
                SpecialTeams.AdvanceKickStep();
            }
        }


        public void OnPassCompleted(Node2D receiver)
        {
            _activeBallCarrier = receiver;
            _cameraTarget = receiver;

            if (receiver.GlobalPosition.Y < _furthestBallY)
                _furthestBallY = receiver.GlobalPosition.Y;

            if (_furthestBallY <= Rules.Field.OpponentGoalLineY)
            {
                EndPlay("Touchdown", isIncomplete: false);
                return;
            }

            CurrentState = PlayState.BallCaught;
            GD.Print("¡PASE COMPLETO! Corre con el receptor.");
        }

        public bool TryEndTackle(Node2D carrier, string reason)
        {
            if (carrier == null || carrier != _activeBallCarrier)
                return false;

            if (CurrentState == PlayState.BallCaught &&
                carrier is WideReceiverController receiver &&
                receiver.HasBall)
            {
                receiver.PlayTackledAnimation();
            }

            else if (CurrentState == PlayState.InPlay &&
                     carrier is QuarterbackController quarterback &&
                     quarterback.HasBall)
            {
                quarterback.PlayTackledAnimation();
            }

            else
            {
                return false;
            }

            EndPlay(reason);

            return true;
        }


        public void EndPlay(string reason, bool isIncomplete = false)
        {
            if (CurrentState == PlayState.PlayDead) return;

            CurrentState = PlayState.PlayDead;
            bool wasPatAttempt = Rules.IsPatAttempt;
            PlayResult result = Rules.ResolvePlay(_furthestBallY, isIncomplete);

            if (result.Outcome == PlayOutcomeType.Touchdown && !wasPatAttempt)
            {
                _waitingForPatChoice = true;
                _autoResetTimer = 0.0f;
                Hud?.ShowPatDecision(true);
                RefreshHud("¡TOUCHDOWN! (+6 PTS) — Elige Punto Extra (+1) o Conversión (+2)");
            }
            else
            {
                _waitingForPatChoice = false;
                _autoResetTimer = 2.0f; // En 2 segundos alinea automáticamente la siguiente jugada
                RefreshHud($"{reason.ToUpper()} — {result.Message}");
            }
        }


        public void ResetPlay()
        {
            CurrentState = PlayState.PreSnap;
            _cameraTarget = QuarterbackNode;
            _activeBallCarrier = QuarterbackNode;

            float losY = Rules.LineOfScrimmageY;

            if (QuarterbackNode != null)
            {
                QuarterbackNode.GlobalPosition = new Vector2(Rules.Field.CenterX, losY + Rules.Field.YardsToUnits(QbOffsetYards));
                QuarterbackNode.Call("ResetPlayer");
            }

            ApplyPlayFormation();

            if (LineOfScrimmageVisual != null)
                LineOfScrimmageVisual.Position = new Vector2(0, losY);

            if (FirstDownLineVisual != null)
            {
                FirstDownLineVisual.Position = new Vector2(0, Rules.FirstDownLineY);
                FirstDownLineVisual.Visible = Rules.FirstDownLineY > Rules.Field.OpponentGoalLineY;
            }

            if (MainCamera != null && _cameraTarget != null)
            {
                MainCamera.GlobalPosition = _cameraTarget.GlobalPosition;
                MainCamera.ResetSmoothing();
            }

            if (MainCamera != null && QuarterbackNode != null)
            {
                _cameraTarget = QuarterbackNode;
                MainCamera.GlobalPosition = QuarterbackNode.GlobalPosition;
                MainCamera.ResetSmoothing();
                MainCamera.ForceUpdateScroll();
            }

            RefreshHud("ELIGE JUGADA Y PRESIONA SNAP");

            string currentPlayName = _playbook.Count > 0 ? _playbook[_selectedPlayIndex].Name : "Sin Playbook";
            GD.Print($"PRE-SNAP | {Rules.GetSituationSummary()} | Jugada: {currentPlayName} (Teclas 1-3 para cambiar, ESPACIO para Snap)");
        }


        private void ApplyPlayFormation()
        {
            float losY = Rules.LineOfScrimmageY;
            PlayDefinition play = (_playbook.Count > _selectedPlayIndex) ? _playbook[_selectedPlayIndex] : null;

            for (int i = 0; i < Receivers.Count; i++)
            {
                var wr = Receivers[i];
                if (wr == null) continue;

                if (play != null && i < play.Receivers.Count)
                {
                    var assignment = play.Receivers[i];
                    wr.GlobalPosition = new Vector2(Rules.Field.CenterX + assignment.StartOffset.X, losY + assignment.StartOffset.Y);
                    wr.ResetPlayer();
                    wr.AssignRoute(assignment.Waypoints.Select(p => p.ToVector2()).ToArray());
                }

                // Alineamos al defensor correspondiente frente a este receptor
                if (i < Defenders.Count && Defenders[i] != null)
                {
                    Defenders[i].GlobalPosition = new Vector2(wr.GlobalPosition.X, losY + Rules.Field.YardsToUnits(DefenderOffsetYards));
                    Defenders[i].ResetPlayer();
                }
            }
        }


        public void StartKickoff()
        {
            if (SpecialTeams == null || QuarterbackNode == null) return;

            CurrentState = PlayState.Kickoff;
            Vector2 kickPos = new Vector2(Rules.Field.CenterX, Rules.Field.YardLineFromOwnGoal(25f));
            QuarterbackNode.GlobalPosition = kickPos;
            _cameraTarget = QuarterbackNode;

            if (MainCamera != null)
                MainCamera.Zoom = new Vector2(0.55f, 0.55f);

            SpecialTeams.BeginKickoff(
                kickPos,
                onBallKicked: (ballInAir) =>
                {
                    // La cámara sigue el trayecto del balón por toda la cancha
                    _cameraTarget = ballInAir;
                },
                onBallLanded: (landingPoint) =>
                {
                    // Touchback: reiniciar en la yarda 25 propia.
                    float newScrimmageY = (landingPoint.Y <= Rules.Field.OpponentGoalLineY)
                        ? Rules.Field.YardLineFromOwnGoal(25f)
                        : Mathf.Clamp(
                            landingPoint.Y,
                            Rules.Field.YardLineFromOpponentGoal(5f),
                            Rules.Field.YardLineFromOwnGoal(20f));

                    Rules.ResetDrive(newScrimmageY);

                    if (MainCamera != null)
                        MainCamera.Zoom = new Vector2(0.8f, 0.8f);

                    ResetPlay();
                }
            );
        }


        public void StartFieldGoal()
        {
            if (SpecialTeams == null || QuarterbackNode == null) return;

            CurrentState = PlayState.Kickoff; // Reutiliza el estado de patada
            Vector2 kickPos = new Vector2(Rules.Field.CenterX, Rules.LineOfScrimmageY + Rules.Field.YardsToUnits(7f));
            QuarterbackNode.GlobalPosition = kickPos;
            _cameraTarget = QuarterbackNode;

            if (MainCamera != null)
                MainCamera.Zoom = new Vector2(0.55f, 0.55f);

            SpecialTeams.BeginFieldGoal(
                kickPos,
                onBallKicked: (ballInAir) => { _cameraTarget = ballInAir; },
                onFieldGoalResolved: (isGood) =>
                {
                    _cameraTarget = QuarterbackNode; // ¡CLAVE! Quitamos el balón destruido como objetivo de cámara

                    PlayResult res = Rules.ResolveFieldGoal(isGood);

                    if (MainCamera != null)
                    {
                        MainCamera.Zoom = new Vector2(0.8f, 0.8f);
                        if (QuarterbackNode != null)
                        {
                            MainCamera.GlobalPosition = QuarterbackNode.GlobalPosition;
                            MainCamera.ResetSmoothing();
                        }
                    }

                    CurrentState = PlayState.PlayDead;
                    _waitingForPatChoice = false;
                    _autoResetTimer = 2.0f;
                    RefreshHud(res.Message);
                }
            );
        }


        public void SetupExtraPointKick()
        {
            _waitingForPatChoice = false;
            Hud?.ShowPatDecision(false);
            Rules.IsPatAttempt = true;
            Rules.PatPointsValue = 1;
            Rules.ResetDrive(Rules.Field.YardLineFromOpponentGoal(15f));
            StartFieldGoal();
        }


        public void SetupTwoPointConversion()
        {
            _waitingForPatChoice = false;
            Hud?.ShowPatDecision(false);
            Rules.IsPatAttempt = true;
            Rules.PatPointsValue = 2;
            Rules.ResetDrive(Rules.Field.YardLineFromOpponentGoal(2f));
            ResetPlay();
            Hud?.ShowBanner("CONVERSIÓN DE 2 PUNTOS: Elige jugada y presiona SNAP");
        }


        private void RefreshHud(string bannerText = "")
        {
            if (Hud == null) return;

            int mins = (int)(Rules.QuarterTimeRemaining / 60);
            int secs = (int)(Rules.QuarterTimeRemaining % 60);
            string downText = Rules.IsPatAttempt ? $"PAT (+{Rules.PatPointsValue})" : $"{Rules.CurrentDown}° & {Rules.GetYardsToGo()}";
            string clockText = $"Q{Rules.Quarter}  {mins:00}:{secs:00}";

            Hud.UpdateScoreboard(Rules.HomeScore, Rules.AwayScore, downText, clockText);
            Hud.SetPreSnapVisible(CurrentState == PlayState.PreSnap);
            if (!string.IsNullOrEmpty(bannerText))
                Hud.ShowBanner(bannerText);
        }
    }
}