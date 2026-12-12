using Godot;
using System;

namespace CyberDown.Gameplay
{
    public partial class Football : Area2D
    {
        [Export] public float FlightSpeed { get; set; } = 600.0f;
        [Export] public float MaxArcHeight { get; set; } = 85.0f;

        public float CurrentHeightZ { get; private set; } = 0.0f;
        public bool IsInAir { get; private set; } = false;
        public bool IsKick { get; set; } = false;

        public Vector2 TargetPosition => _targetPos;

        public bool IsDescending => IsInAir && _elapsedTime >= _flightDuration * 0.5f;

        public float TimeRemaining => Mathf.Max(0.0f, _flightDuration - _elapsedTime);

        public float PredictHeight(float secondsAhead)
        {
            float progress = Mathf.Clamp(
                (_elapsedTime + secondsAhead) /
                Mathf.Max(_flightDuration, 0.001f),
                0.0f,
                1.0f
            );

            return Mathf.Sin(progress * Mathf.Pi) * MaxArcHeight;
        }

        private Vector2 _startPos;
        private Vector2 _targetPos;
        private float _flightDuration;
        private float _elapsedTime = 0.0f;
        private float _groundGraceTimer = 0.0f;
        private bool _landed = false;
        private Control _ballVisual;

        public event Action<Vector2> OnBallLanded;

        public override void _Ready()
        {
            AddToGroup("football");

            _ballVisual = GetNode<Control>("BallVisual");

            Sprite2D ballSprite =
                GetNode<Sprite2D>("BallVisual/BallSprite");

            // Ocultar el rectángulo provisional
            _ballVisual.SelfModulate = new Color(1, 1, 1, 0);

            // Centrar el sprite y su punto de escalado
            _ballVisual.PivotOffset = _ballVisual.Size / 2.0f;
            ballSprite.Position = _ballVisual.Size / 2.0f;

            ballSprite.Centered = true;

            ballSprite.TextureFilter =
                CanvasItem.TextureFilterEnum.Nearest;
        }


        public void Launch(Vector2 from, Vector2 to, float customSpeed = 600.0f, float customArcHeight = 85.0f)
        {
            _startPos = from;
            _targetPos = to;
            GlobalPosition = _startPos;

            MaxArcHeight = customArcHeight;
            float distance = _startPos.DistanceTo(_targetPos);
            _flightDuration = Mathf.Max(distance / customSpeed, 0.1f);
            _elapsedTime = 0.0f;
            _groundGraceTimer = 0.0f;
            _landed = false;
            IsInAir = true;

            Rotation = (_targetPos - _startPos).Angle();
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;

            if (_landed)
            {
                // 0.1 segundos extra en el suelo para que el Area2D del receptor alcance a detectar el balón
                _groundGraceTimer += dt;
                if (_groundGraceTimer >= 0.1f)
                {
                    IsInAir = false;

                    if (IsKick)
                    {
                        OnBallLanded?.Invoke(GlobalPosition);
                    }
                    else
                    {
                        PlayManager.Instance?.EndPlay("Pase incompleto", isIncomplete: true);
                    }

                    GD.Print("El balón tocó el césped.");
                    QueueFree();
                }
                return;
            }

            if (!IsInAir) return;

            _elapsedTime += dt;
            float progress = Mathf.Clamp(_elapsedTime / _flightDuration, 0.0f, 1.0f);

            GlobalPosition = _startPos.Lerp(_targetPos, progress);

            CurrentHeightZ = Mathf.Sin(progress * Mathf.Pi) * MaxArcHeight;
            // Posicionar el balón por encima de su sombra
            Vector2 visualCenter = ToLocal(
                GlobalPosition + Vector2.Up * CurrentHeightZ
            );

            _ballVisual.Position =
                visualCenter - _ballVisual.PivotOffset;

            // Aumentar ligeramente el tamaño durante el vuelo
            float scaleFactor = 1.0f;

            if (MaxArcHeight > 0.0f)
            {
                scaleFactor +=
                    (CurrentHeightZ / MaxArcHeight) * 0.45f;
            }

            _ballVisual.Scale =
                new Vector2(scaleFactor, scaleFactor);


            if (progress >= 1.0f)
            {
                CurrentHeightZ = 0.0f;
                _landed = true;
            }
        }

        public void Catch()
        {
            IsInAir = false;
            _landed = false;
            QueueFree();
        }
    }
}