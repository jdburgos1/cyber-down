using Godot;
using CyberDown.Gameplay; // Importamos el namespace donde está Football

namespace CyberDown.Players
{
    public partial class QuarterbackController : CharacterBody2D
    {
        [Export] public float MaxSpeed { get; set; } = 260.0f;
        [Export] public float Acceleration { get; set; } = 1400.0f;
        [Export] public float Friction { get; set; } = 1100.0f;

        // Arrastraremos aquí la escena Football.tscn desde el Inspector
        [Export] public PackedScene FootballScene { get; set; }

        private bool _hasThrown = false;

        public override void _PhysicsProcess(double delta)
        {

            // Solo permitimos mover al QB cuando la jugada está en curso y aún no ha lanzado
            if (PlayManager.Instance == null || PlayManager.Instance.CurrentState != PlayState.InPlay || _hasThrown)
            {
                Velocity = Velocity.MoveToward(Vector2.Zero, Friction * (float)delta);
                MoveAndSlide();
                return;
            }

            float dt = (float)delta;
            Vector2 inputDirection = Input.GetVector("move_left", "move_right", "move_up", "move_down");
            Vector2 targetVelocity = inputDirection * MaxSpeed;

            if (inputDirection != Vector2.Zero)
                Velocity = Velocity.MoveToward(targetVelocity, Acceleration * dt);
            else
                Velocity = Velocity.MoveToward(Vector2.Zero, Friction * dt);

            MoveAndSlide();
        }

        // _UnhandledInput detecta clics o teclas que no fueron capturados por botones de interfaz
        /*public override void _UnhandledInput(InputEvent @event)
        {
            if (PlayManager.Instance == null || PlayManager.Instance.CurrentState != PlayState.InPlay || _hasThrown)
                return;

            if (@event is InputEventMouseButton mouseEvent && mouseEvent.Pressed && mouseEvent.ButtonIndex == MouseButton.Left)
            {
                ThrowBall(GetGlobalMousePosition());
            }
        }*/

        public override void _Input(InputEvent @event)
        {
            if (PlayManager.Instance == null || PlayManager.Instance.CurrentState != PlayState.InPlay || _hasThrown)
                return;

            if (@event is InputEventMouseButton mouseEvent && mouseEvent.Pressed && mouseEvent.ButtonIndex == MouseButton.Left)
            {
                // Si el clic cayó dentro del joystick o del botón táctil, no lanzamos pase
                if (CyberDown.UI.TouchControls.Instance != null && CyberDown.UI.TouchControls.Instance.IsPointOverControls(mouseEvent.Position))
                    return;

                ThrowBall(GetGlobalMousePosition());
            }
        }

        private void ThrowBall(Vector2 targetPosition)
        {
            if (FootballScene == null) return;

            _hasThrown = true; // Evita lanzar múltiples balones en la misma jugada

            // Instanciamos una copia del balón y la añadimos a la escena principal (GetParent())
            Football ball = FootballScene.Instantiate<Football>();
            GetParent().AddChild(ball);
            ball.Launch(GlobalPosition, targetPosition);
        }

        public void ResetPlayer()
        {
            _hasThrown = false;
            Velocity = Vector2.Zero;
        }
    }
}