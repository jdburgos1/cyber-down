using Godot;
using CyberDown.Gameplay;

namespace CyberDown.Players
{
    public partial class QuarterbackController : CharacterBody2D
    {
        [Export] public float MaxSpeed { get; set; } = 260.0f;
        [Export] public float Acceleration { get; set; } = 1400.0f;
        [Export] public float Friction { get; set; } = 1100.0f;

        [Export] public PackedScene FootballScene { get; set; }

        // Tiempo de preparación antes de soltar el balón
        [Export] public float ThrowReleaseDelay { get; set; } = 0.10f;

        private bool _hasThrown = false;
        private bool _throwPending = false;
        private float _throwTimer = 0.0f;
        private Vector2 _throwTarget;

        private AnimatedSprite2D _sprite;
        private Marker2D _ballSocket;
        private Sprite2D _heldBall;
        private bool _isTackled = false;
        private Sprite2D _selectionRing;

        public bool HasBall => !_hasThrown || _throwPending;

        public override void _Ready()
        {
            _selectionRing = GetNodeOrNull<Sprite2D>("SelectionRing");
            _sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");

            _ballSocket = GetNode<Marker2D>("BallSocket");

            _heldBall = GetNode<Sprite2D>("BallSocket/HeldBall");

            _sprite.Play("idle");

            UpdateHeldBall();
        }

        private bool IsPlayActive()
        {
            return PlayManager.Instance != null &&
                   PlayManager.Instance.CurrentState == PlayState.InPlay;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_isTackled)
            {
                Velocity = Vector2.Zero;
                return;
            }
            float dt = (float)delta;

            // Movimiento original del quarterback
            if (!IsPlayActive() || _hasThrown)
            {
                Velocity = Velocity.MoveToward(
                    Vector2.Zero, Friction * dt);
            }
            else
            {
                Vector2 inputDirection = Input.GetVector(
                    "move_left",
                    "move_right",
                    "move_up",
                    "move_down"
                );

                Vector2 targetVelocity = inputDirection * MaxSpeed;

                if (inputDirection != Vector2.Zero)
                {
                    Velocity = Velocity.MoveToward(
                        targetVelocity, Acceleration * dt);
                }
                else
                {
                    Velocity = Velocity.MoveToward(
                        Vector2.Zero, Friction * dt);
                }
            }

            MoveAndSlide();

            // Controlar la preparación del lanzamiento
            if (_throwPending)
            {
                if (!IsPlayActive())
                {
                    _throwPending = false;
                }
                else
                {
                    _throwTimer -= dt;

                    if (_throwTimer <= 0.0f)
                        ReleaseBall();
                }
            }

            UpdateAnimation();
            UpdateHeldBall();
        }

        private void UpdateAnimation()
        {
            // No interrumpir animaciones de acción
            if (_throwPending)
                return;

            if (_sprite.IsPlaying() &&
                (_sprite.Animation == "throw" ||
                 _sprite.Animation == "catch"))
            {
                return;
            }

            if (Velocity.Length() > 5.0f)
                _sprite.Play("run");
            else
                _sprite.Play("idle");
        }

        private void UpdateHeldBall()
        {
            // Mostrar el balón únicamente durante la posesión
            _heldBall.Visible = IsPlayActive() &&
                                (!_hasThrown || _throwPending);

            if (!_heldBall.Visible)
                return;

            // Posición del balón al preparar el lanzamiento
            if (_throwPending)
            {
                _ballSocket.Position = new Vector2(24, -21);
                _heldBall.RotationDegrees = -35.0f;
                return;
            }

            // Posición del balón durante la carrera
            if (_sprite.Animation == "run")
            {
                if (_sprite.Frame == 0)
                {
                    _ballSocket.Position = new Vector2(27, 15);
                }
                else
                {
                    _ballSocket.Position = new Vector2(27, 6);
                }

                _heldBall.RotationDegrees = 90.0f;
            }
            else
            {
                // Posición de reposo
                _ballSocket.Position = new Vector2(27, 12);
                _heldBall.RotationDegrees = 90.0f;
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (!IsPlayActive() || _hasThrown)
                return;

            if (@event is InputEventMouseButton mouseEvent &&
                mouseEvent.Pressed &&
                mouseEvent.ButtonIndex == MouseButton.Left)
            {
                if (CyberDown.UI.TouchControls.Instance != null &&
                    CyberDown.UI.TouchControls.Instance
                    .IsPointOverControls(mouseEvent.Position))
                {
                    return;
                }

                ThrowBall(GetGlobalMousePosition());
            }
        }

        private void ThrowBall(Vector2 targetPosition)
        {
            if (FootballScene == null)
                return;

            _hasThrown = true;
            _throwPending = true;
            _throwTarget = targetPosition;
            _throwTimer = ThrowReleaseDelay;

            // Levantar el brazo antes de lanzar
            _sprite.Stop();
            _sprite.Play("throw");

            UpdateHeldBall();
        }

        private void ReleaseBall()
        {
            _throwPending = false;

            // Obtener la posición de salida desde la mano
            Vector2 releasePosition = _ballSocket.GlobalPosition;

            // Ocultar el balón sostenido
            _heldBall.Visible = false;

            // Crear el balón independiente
            Football ball = FootballScene.Instantiate<Football>();

            GetParent().AddChild(ball);

            ball.Launch(releasePosition, _throwTarget);
        }

        public void PlayCatchAnimation()
        {
            _sprite.Stop();
            _sprite.Play("catch");
        }

        public void PlayTackledAnimation()
        {
            _isTackled = true;
            _hasThrown = true;
            _throwPending = false;
            _throwTimer = 0.0f;

            Velocity = Vector2.Zero;

            _heldBall.Hide();

            _sprite.FlipH = false;
            _sprite.Stop();
            _sprite.Play("tackled");
        }

        public override void _Process(double delta)
        {
            UpdateSelectionRing();
        }

        private void UpdateSelectionRing()
        {
            if (_selectionRing == null)
                return;

            var manager = PlayManager.Instance;

            if (manager == null)
            {
                _selectionRing.Hide();
                return;
            }

            bool isPreSnap =
                manager.CurrentState == PlayState.PreSnap;

            bool isControllingQB =
                manager.CurrentState == PlayState.InPlay &&
                manager.ActiveBallCarrier == this &&
                HasBall;

            _selectionRing.Visible =
                !_isTackled &&
                (isPreSnap || isControllingQB);
        }


        public void ResetPlayer()
        {
            _isTackled = false;
            _hasThrown = false;
            _throwPending = false;
            _throwTimer = 0.0f;

            Velocity = Vector2.Zero;

            if (_sprite != null)
            {
                _sprite.Stop();
                _sprite.Play("idle");

                UpdateHeldBall();
            }
        }
    }
}
