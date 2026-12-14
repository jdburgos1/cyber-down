using Godot;
using CyberDown.Gameplay;

namespace CyberDown.Players
{
    public partial class WideReceiverController : CharacterBody2D
    {
        [Export] public float RunSpeed { get; set; } = 175.0f;
        [Export] public float BallCarrierSpeed { get; set; } = 250.0f;
        [Export] public float MaxCatchHeight { get; set; } = 55.0f;

        // NUEVO: Configuración de recepción
        [Export] public float NormalCatchRadius { get; set; } = 40.0f;
        [Export] public float DiveCatchRadius { get; set; } = 90.0f;
        [Export] public float DiveSpeed { get; set; } = 300.0f;
        [Export] public float DiveDuration { get; set; } = 0.25f;
        [Export] public float DivePreparationTime { get; set; } = 0.083f;
        [Export] public float CatchDuration { get; set; } = 0.20f;

        [Export]
        public Vector2[] RouteWaypoints { get; set; } = new Vector2[]
        {
            new Vector2(0, -320),
            new Vector2(-160, -480)
        };

        private Vector2 _startPosition;
        private int _currentWaypointIndex = 0;
        private bool _hasBall = false;

        private Area2D _catchZone;
        private ColorRect _visual;
        private AnimatedSprite2D _sprite;

        private Marker2D _ballSocket;
        private Sprite2D _heldBall;

        private Sprite2D _selectionRing;

        // NUEVO: Estados de animación
        private bool _isTackled = false;
        private float _catchTimer = 0.0f;
        private float _diveTimer = 0.0f;

        private Football _diveBall;
        private ulong _lastDiveBallId = 0;

        public bool HasBall => _hasBall;

        public override void _Ready()
        {
            _ballSocket = GetNode<Marker2D>("BallSocket");
            _heldBall = GetNode<Sprite2D>("BallSocket/HeldBall");

            _selectionRing = GetNodeOrNull<Sprite2D>("SelectionRing");
            _selectionRing?.Hide();

            _heldBall.Hide();
            _startPosition = GlobalPosition;

            _visual = GetNode<ColorRect>("VisualPlaceholder");
            _catchZone = GetNode<Area2D>("CatchZone");
            _sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");

            // Ocultar representación provisional
            _visual.Hide();

            _catchZone.AreaEntered += OnBallEntered;

            _sprite.Play("idle");
        }

        public override void _PhysicsProcess(double delta)
        {
            if (PlayManager.Instance == null)
                return;

            float dt = (float)delta;

            PlayState state =
                PlayManager.Instance.CurrentState;

            // Mantener la pose de derribo
            if (_isTackled)
            {
                Velocity = Vector2.Zero;
                return;
            }

            // Antes del snap o al finalizar la jugada
            if (state == PlayState.PreSnap ||
                state == PlayState.PlayDead)
            {
                Velocity = Vector2.Zero;

                _diveTimer = 0.0f;
                _catchTimer = 0.0f;
                _diveBall = null;

                _sprite.FlipH = false;

                SetAnimation("idle");
                return;
            }

            // Sin posesión: ejecutar ruta y buscar el balón
            if (state == PlayState.InPlay && !_hasBall)
            {
                // Revisar balones que ya están dentro de CatchZone
                CheckOverlappingBalls();

                if (_hasBall)
                    return;

                // Continuar un lanzamiento ya iniciado
                if (_diveTimer > 0.0f)
                {
                    UpdateDive(dt);

                    CheckOverlappingBalls();
                    return;
                }

                Football nearbyBall = FindNearbyBall();

                if (nearbyBall != null)
                {
                    float distance = GlobalPosition.DistanceTo(
                        nearbyBall.GlobalPosition
                    );

                    // Recepción normal
                    if (distance <= NormalCatchRadius)
                    {
                        _sprite.FlipH = false;

                        RunRoute();
                        SetAnimation("catch");
                    }

                    // Recepción difícil
                    else if (CanStartDive(nearbyBall, distance))
                    {
                        StartDive(nearbyBall);

                        UpdateDive(dt);
                    }
                    else
                    {
                        RunRoute();
                        UpdateMovementAnimation();
                    }
                }
                else
                {
                    RunRoute();
                    UpdateMovementAnimation();
                }

                CheckOverlappingBalls();
            }

            // Con posesión: control manual
            else if (state == PlayState.BallCaught && _hasBall)
            {
                ControlBallCarrier();

                // Mantener brevemente la pose de recepción
                if (_catchTimer > 0.0f)
                {
                    _catchTimer -= dt;
                    return;
                }

                UpdateMovementAnimation();
            }
            else
            {
                // Otro receptor tiene la posesión
                Velocity = Vector2.Zero;

                _diveTimer = 0.0f;
                _diveBall = null;

                _sprite.FlipH = false;
                SetAnimation("idle");
            }
        }

        public void AssignRoute(Vector2[] newWaypoints)
        {
            RouteWaypoints = newWaypoints;
            _currentWaypointIndex = 0;
        }

        private void RunRoute()
        {
            if (_currentWaypointIndex < RouteWaypoints.Length)
            {
                Vector2 rawTarget =
                    _startPosition +
                    RouteWaypoints[_currentWaypointIndex];

                Vector2 targetPoint = new Vector2(
                    Mathf.Clamp(rawTarget.X, 14.0f, 1266.0f),
                    Mathf.Max(rawTarget.Y, 30.0f)
                );

                Vector2 direction =
                    GlobalPosition.DirectionTo(targetPoint);

                Velocity = direction * RunSpeed;

                MoveAndSlide();

                if (GlobalPosition.DistanceTo(targetPoint) < 10.0f)
                {
                    _currentWaypointIndex++;
                }
            }
            else
            {
                Velocity = Vector2.Zero;
            }
        }

        private void ControlBallCarrier()
        {
            Vector2 inputDirection = Input.GetVector(
                "move_left",
                "move_right",
                "move_up",
                "move_down"
            );

            Velocity = inputDirection * BallCarrierSpeed;

            MoveAndSlide();
        }

        // NUEVO: Detectar balones cercanos antes del contacto
        private Football FindNearbyBall()
        {
            Football closestBall = null;

            float closestDistance = DiveCatchRadius;

            foreach (Node node in GetTree().GetNodesInGroup("football"))
            {
                if (node is not Football ball)
                    continue;

                if (!IsValidPass(ball))
                    continue;

                // Evitar reaccionar demasiado pronto
                if (!ball.IsDescending)
                    continue;

                if (ball.CurrentHeightZ > MaxCatchHeight + 20.0f)
                    continue;

                float distance =
                    GlobalPosition.DistanceTo(ball.GlobalPosition);

                if (distance <= closestDistance)
                {
                    closestDistance = distance;
                    closestBall = ball;
                }
            }

            return closestBall;
        }

        private bool IsValidPass(Football ball)
        {
            return GodotObject.IsInstanceValid(ball) &&
                   !ball.IsQueuedForDeletion() &&
                   ball.IsInAir &&
                   !ball.IsKick;
        }

        private bool CanStartDive(Football ball, float distance)
        {
            if (distance <= NormalCatchRadius ||
                distance > DiveCatchRadius)
                return false;

            if (_lastDiveBallId == ball.GetInstanceId())
                return false;

            float targetDistance =
                GlobalPosition.DistanceTo(ball.TargetPosition);

            if (targetDistance <= NormalCatchRadius)
                return false;

            if (targetDistance > DiveCatchRadius + 30.0f)
                return false;

            if (CanCatchNormally(ball))
                return false;

            return true;
        }

        private bool CanCatchNormally(Football ball)
        {
            float remaining = ball.TimeRemaining;

            for (int i = 0; i <= 12; i++)
            {
                float fraction = i / 12.0f;
                float time = remaining * fraction;

                Vector2 futureBallPosition =
                    ball.GlobalPosition.Lerp(
                        ball.TargetPosition, fraction
                    );

                Vector2 futureReceiverPosition =
                    PredictRoutePosition(time);

                float futureDistance =
                    futureReceiverPosition.DistanceTo(
                        futureBallPosition
                    );

                // Si el balón pasará cerca del receptor
                // a una altura alcanzable, basta con catch.
                if (futureDistance <= NormalCatchRadius &&
                    ball.PredictHeight(time) <= MaxCatchHeight)
                {
                    return true;
                }
            }
            return false;
        }

        private Vector2 PredictRoutePosition(float secondsAhead)
        {
            Vector2 position = GlobalPosition;

            float movement = Mathf.Max(
                0.0f, secondsAhead * RunSpeed
            );

            for (int i = _currentWaypointIndex;
                 i < RouteWaypoints.Length; i++)
            {
                Vector2 rawTarget =
                    _startPosition + RouteWaypoints[i];

                Vector2 target = new Vector2(
                    Mathf.Clamp(rawTarget.X, 14.0f, 1266.0f),
                    Mathf.Max(rawTarget.Y, 30.0f)
                );

                float distance = position.DistanceTo(target);

                if (movement < distance)
                    return position.MoveToward(target, movement);

                position = target;
                movement -= distance;
            }
            return position;
        }



        // NUEVO: Iniciar dive catch
        private void StartDive(Football ball)
        {
            _diveBall = ball;
            _diveTimer = DiveDuration;

            _lastDiveBallId = ball.GetInstanceId();

            // Orientar el lanzamiento hacia el balón
            _sprite.FlipH =
                ball.GlobalPosition.X < GlobalPosition.X;

            _sprite.Stop();
            _sprite.Play("dive_catch");
        }

        // NUEVO: Movimiento físico durante el dive
        private void UpdateDive(float dt)
        {
            if (!IsValidPass(_diveBall))
            {
                _diveTimer = 0.0f;
                _diveBall = null;

                Velocity = Vector2.Zero;
                UpdateMovementAnimation();
                return;
            }

            float elapsed = DiveDuration - _diveTimer;

            _diveTimer = Mathf.Max(
                0.0f,
                _diveTimer - dt
            );

            // Primer fotograma: levantar los brazos
            if (elapsed < DivePreparationTime)
            {
                Velocity = Vector2.Zero;
                return;
            }

            // Segundo fotograma: impulsarse hacia el balón
            Vector2 target = new Vector2(
                Mathf.Clamp(_diveBall.GlobalPosition.X,
                            14.0f, 1266.0f),

                Mathf.Max(_diveBall.GlobalPosition.Y,
                          30.0f)
            );

            Vector2 direction =
                GlobalPosition.DirectionTo(target);

            float distance =
                GlobalPosition.DistanceTo(target);

            float speed = Mathf.Min(
                DiveSpeed,
                distance / Mathf.Max(dt, 0.001f)
            );

            Velocity = direction * speed;

            MoveAndSlide();

            if (_diveTimer <= 0.0f)
            {
                _diveBall = null;
                Velocity = Vector2.Zero;
            }
        }

        // NUEVO: Comprobar la altura mientras el balón
        // permanece dentro de CatchZone
        private void CheckOverlappingBalls()
        {
            if (_hasBall)
                return;

            foreach (Area2D area in _catchZone.GetOverlappingAreas())
            {
                OnBallEntered(area);

                if (_hasBall)
                    break;
            }
        }

        private void OnBallEntered(Area2D area)
        {
            if (_hasBall || _isTackled)
                return;

            if (PlayManager.Instance == null ||
                PlayManager.Instance.CurrentState != PlayState.InPlay)
                return;

            if (area is not Football ball)
                return;

            if (!IsValidPass(ball))
                return;

            // Mantener la condición original de recepción
            if (ball.CurrentHeightZ <= MaxCatchHeight)
            {
                bool wasDiving =
                    _diveTimer > 0.0f ||
                    (_sprite.Animation == "dive_catch" &&
                     _sprite.IsPlaying());

                _hasBall = true;

                if (wasDiving)
                {
                    // Terminar visualmente el dive catch
                    _catchTimer = Mathf.Max(
                        _diveTimer,
                        0.10f
                    );
                }
                else
                {
                    _catchTimer = CatchDuration;

                    _sprite.Stop();
                    _sprite.Play("catch");
                }

                _diveTimer = 0.0f;
                _diveBall = null;

                ball.Catch();

                GD.Print("¡PASE COMPLETO! El receptor atrapó el balón.");

                // Transferencia original del control y cámara
                PlayManager.Instance?.OnPassCompleted(this);
            }
        }

        // NUEVO: No reiniciar la animación en cada frame
        private void SetAnimation(string animationName)
        {
            if (_sprite.Animation != animationName)
            {
                _sprite.Play(animationName);
            }
        }

        private void UpdateMovementAnimation()
        {
            _sprite.FlipH = false;

            if (Velocity.Length() > 5.0f)
                if (_hasBall)
                    SetAnimation("run_ball");
                else
                    SetAnimation("run");
            else
                SetAnimation("idle");
        }

        // NUEVO: Disponible para el sistema de tackles
        public void PlayTackledAnimation()
        {
            _heldBall?.Hide();
            _isTackled = true;

            _diveTimer = 0.0f;
            _catchTimer = 0.0f;
            _diveBall = null;

            Velocity = Vector2.Zero;

            _sprite.FlipH = false;

            _sprite.Stop();
            _sprite.Play("tackled");
        }

        public override void _Process(double delta)
        {
            UpdateHeldBall();
            UpdateSelectionRing();
        }

        private void UpdateSelectionRing()
        {
            if (_selectionRing == null)
                return;

            var manager = PlayManager.Instance;

            _selectionRing.Visible =
                manager != null &&
                manager.CurrentState == PlayState.BallCaught &&
                manager.ActiveBallCarrier == this &&
                _hasBall &&
                !_isTackled;
        }

        private void UpdateHeldBall()
        {
            if (_heldBall == null || _ballSocket == null)
                return;

            // Mostrar el balón únicamente cuando existe posesión.
            _heldBall.Visible = _hasBall && !_isTackled;

            if (!_heldBall.Visible)
                return;

            // Recepción normal: balón en las manos levantadas.
            if (_sprite.Animation == "catch")
            {
                _ballSocket.Position = new Vector2(30, -30);
                _heldBall.RotationDegrees = 0.0f;
            }

            // Recepción mediante lanzamiento.
            else if (_sprite.Animation == "dive_catch")
            {
                float side = _sprite.FlipH ? -1.0f : 1.0f;

                if (_sprite.Frame == 0)
                {
                    _ballSocket.Position =
                        new Vector2(30 * side, -30);
                }
                else
                {
                    _ballSocket.Position =
                        new Vector2(33 * side, -24);
                }

                _heldBall.RotationDegrees = 35.0f * side;
            }

            // Carrera o reposo con el balón protegido.
            else
            {
                _ballSocket.Position = new Vector2(21, 6);
                _heldBall.RotationDegrees = 90.0f;
            }
        }

        public void ResetPlayer()
        {
            _heldBall?.Hide();
            _startPosition = GlobalPosition;

            _hasBall = false;
            _isTackled = false;
            _currentWaypointIndex = 0;

            _catchTimer = 0.0f;
            _diveTimer = 0.0f;
            _diveBall = null;
            _lastDiveBallId = 0;

            Velocity = Vector2.Zero;

            if (_sprite != null)
            {
                _sprite.FlipH = false;

                _sprite.Stop();
                _sprite.Play("idle");
            }

            if (_visual != null)
            {
                _visual.Color = new Color("#ffe600");
                _visual.Hide();
            }
        }
    }
}
