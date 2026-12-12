using Godot;
using CyberDown.Gameplay;

namespace CyberDown.Players
{
    public partial class DefenderController : CharacterBody2D
    {
        [Export] public float CoverageSpeed { get; set; } = 165.0f;
        [Export] public float PursuitSpeed { get; set; } = 235.0f;
        [Export] public Node2D TargetReceiver { get; set; }
        [Export] public Node2D QuarterbackNode { get; set; }

        private readonly Vector2 _coverageOffset =
            new Vector2(0, -80);

        private Area2D _tackleZone;

        public override void _Ready()
        {
            _tackleZone = GetNode<Area2D>("TackleZone");

            _tackleZone.BodyEntered +=
                OnBodyEnteredTackleZone;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (PlayManager.Instance == null || TargetReceiver == null)
                return;

            PlayState state = PlayManager.Instance.CurrentState;

            if (state == PlayState.PreSnap || state == PlayState.PlayDead)
            {
                Velocity = Vector2.Zero;
                return;
            }

            if (state == PlayState.InPlay)
            {
                QuarterbackController qb =
                    PlayManager.Instance.ActiveBallCarrier
                    as QuarterbackController;

                if (qb != null && qb.HasBall)
                {
                    float distance =
                        GlobalPosition.DistanceTo(qb.GlobalPosition);

                    // Detectar contacto en cualquier parte del campo.
                    bool canTackle =
                        _tackleZone.OverlapsBody(qb) ||
                        distance <= 36.0f;

                    if (canTackle)
                    {
                        if (PlayManager.Instance.TryEndTackle( qb,"¡Quarterback tacleado!"))
                        {
                            Velocity = Vector2.Zero;
                            return;
                        }
                    }

                    // Abandonar cobertura si el QB cruza la línea.
                    if (qb.GlobalPosition.Y < PlayManager.Instance.Rules.LineOfScrimmageY)
                    {
                        MoveTowardsPoint(
                            qb.GlobalPosition,
                            PursuitSpeed
                        );

                        return;
                    }
                }

                // Mantener la cobertura normal del receptor.
                Vector2 guardPoint = TargetReceiver.GlobalPosition + _coverageOffset;

                MoveTowardsPoint(guardPoint, CoverageSpeed);
            }


            // Perseguir al receptor con posesión.
            else if (state == PlayState.BallCaught)
            {
                Node2D carrier =
                    PlayManager.Instance.ActiveBallCarrier;

                if (carrier == null)
                    return;

                if (_tackleZone.OverlapsBody(carrier))
                {
                    if (PlayManager.Instance.TryEndTackle(
                        carrier,
                        "¡CRACK! Tacleada completada."))
                    {
                        Velocity = Vector2.Zero;
                        return;
                    }
                }

                MoveTowardsPoint(
                    carrier.GlobalPosition,
                    PursuitSpeed
                );
            }
        }

        private void MoveTowardsPoint(
            Vector2 destination,
            float speed)
        {
            if (GlobalPosition.DistanceTo(destination) < 6.0f)
            {
                Velocity = Vector2.Zero;
                return;
            }

            Vector2 direction =
                GlobalPosition.DirectionTo(destination);

            Velocity = direction * speed;

            MoveAndSlide();
        }

        private void OnBodyEnteredTackleZone(Node2D body)
        {
            if (PlayManager.Instance == null)
                return;

            PlayState state =
                PlayManager.Instance.CurrentState;

            // Tacleo del receptor.
            if (state == PlayState.BallCaught &&
                body == PlayManager.Instance.ActiveBallCarrier)
            {
                PlayManager.Instance.TryEndTackle(
                    body,
                    "¡CRACK! Tacleada completada."
                );
            }

            // Tacleo del quarterback.
            else if (state == PlayState.InPlay &&
                     body == QuarterbackNode)
            {
                PlayManager.Instance.TryEndTackle(
                    body,
                    "¡SACK! Quarterback tacleado."
                );
            }
        }

        public void ResetPlayer()
        {
            Velocity = Vector2.Zero;
        }
    }
}
