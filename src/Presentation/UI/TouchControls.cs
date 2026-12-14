using Godot;

namespace CyberDown.UI
{
    public partial class TouchControls : Control
    {
        [Export] public Control JoystickBase { get; set; }
        [Export] public Control JoystickKnob { get; set; }
        [Export] public float MaxRadius { get; set; } = 52.0f;
        [Export] public float Deadzone { get; set; } = 0.2f;
        [Export] public Control ActionButton { get; set; }

        private int _activeTouchIndex = -1;
        private Vector2 _centerOffset;

        public static TouchControls Instance { get; private set; }

        public override void _EnterTree()
        {
            Instance = this;
        }

        public bool IsPointOverControls(Vector2 screenPosition)
        {
            bool overJoystick = JoystickBase != null && JoystickBase.Visible && JoystickBase.GetGlobalRect().HasPoint(screenPosition);
            bool overAction = ActionButton != null && ActionButton.Visible && ActionButton.GetGlobalRect().HasPoint(screenPosition);
            return overJoystick || overAction;
        }


        public override void _Ready()
        {
            if (JoystickBase != null && JoystickKnob != null)
            {
                _centerOffset = (JoystickBase.Size - JoystickKnob.Size) * 0.5f;
                JoystickKnob.Position = _centerOffset;
            }
        }

        public override void _Input(InputEvent @event)
        {
            // 0. Botón táctil SNAP / PATADA (interceptado antes de que llegue al Quarterback)
            if (ActionButton != null && ActionButton.Visible)
            {
                bool isTouchDown = (@event is InputEventScreenTouch t && t.Pressed && ActionButton.GetGlobalRect().HasPoint(t.Position))
                                || (@event is InputEventMouseButton m && m.Pressed && m.ButtonIndex == MouseButton.Left && ActionButton.GetGlobalRect().HasPoint(m.Position));

                if (isTouchDown)
                {
                    GetViewport().SetInputAsHandled();
                    AnimateActionButtonPress(); // <--- Dispara la animación táctil
                    CyberDown.Gameplay.PlayManager.Instance?.TriggerPrimaryAction();
                    return;
                }
            }

            if (JoystickBase == null || JoystickKnob == null) return;

            // Soporte multitouch real (Android)
            if (@event is InputEventScreenTouch touch)
            {
                if (touch.Pressed && _activeTouchIndex == -1 && JoystickBase.GetGlobalRect().HasPoint(touch.Position))
                {
                    _activeTouchIndex = touch.Index;
                    UpdateJoystick(touch.Position);
                    GetViewport().SetInputAsHandled();
                }
                else if (!touch.Pressed && touch.Index == _activeTouchIndex)
                {
                    ResetJoystick();
                }
            }
            else if (@event is InputEventScreenDrag drag && drag.Index == _activeTouchIndex)
            {
                UpdateJoystick(drag.Position);
                GetViewport().SetInputAsHandled();
            }
            // Emulación con ratón para probar el joystick en Windows
            else if (@event is InputEventMouseButton mouseBtn && mouseBtn.ButtonIndex == MouseButton.Left)
            {
                if (mouseBtn.Pressed && _activeTouchIndex == -1 && JoystickBase.GetGlobalRect().HasPoint(mouseBtn.Position))
                {
                    _activeTouchIndex = 99;
                    UpdateJoystick(mouseBtn.Position);
                    GetViewport().SetInputAsHandled();
                }
                else if (!mouseBtn.Pressed && _activeTouchIndex == 99)
                {
                    ResetJoystick();
                }
            }
            else if (@event is InputEventMouseMotion mouseMotion && _activeTouchIndex == 99)
            {
                UpdateJoystick(mouseMotion.Position);
            }
        }

        private void UpdateJoystick(Vector2 touchPos)
        {
            Vector2 baseCenter = JoystickBase.GlobalPosition + (JoystickBase.Size * 0.5f);
            Vector2 delta = touchPos - baseCenter;
            Vector2 clamped = delta.LimitLength(MaxRadius);

            JoystickKnob.Position = _centerOffset + clamped;
            Vector2 normalized = clamped / MaxRadius;

            ApplyDirectionalAction("move_left", normalized.X < -Deadzone, Mathf.Abs(normalized.X));
            ApplyDirectionalAction("move_right", normalized.X > Deadzone, Mathf.Abs(normalized.X));
            ApplyDirectionalAction("move_up", normalized.Y < -Deadzone, Mathf.Abs(normalized.Y));
            ApplyDirectionalAction("move_down", normalized.Y > Deadzone, Mathf.Abs(normalized.Y));
        }

        private void ResetJoystick()
        {
            _activeTouchIndex = -1;
            if (JoystickKnob != null) 
                JoystickKnob.Position = _centerOffset;

            Input.ActionRelease("move_left"); 
            Input.ActionRelease("move_right");
            Input.ActionRelease("move_up");
            Input.ActionRelease("move_down");
        }

        private void ApplyDirectionalAction(string action, bool active, float strength)
        {
            if (active)
                Input.ActionPress(action, strength);
            else if (Input.IsActionPressed(action))
                Input.ActionRelease(action);
        }


        public void _OnActionButtonPressed()
        {
            GetViewport().SetInputAsHandled(); // Evita que el QB lance el balón hacia el botón

            // Enviamos la acción abstracta para Snap o Patada
            Input.ActionPress("snap_ball");
            GetTree().CreateTimer(0.08).Timeout += () => Input.ActionRelease("snap_ball");
        }

        private void AnimateActionButtonPress()
        {
            if (ActionButton == null) return;

            // Creamos un Tween rápido para efecto de hundimiento y destello neón
            Tween tween = CreateTween();
            tween.SetParallel(true);

            // 1. Se encoge al 88% y cambia a cian brillante al instante
            ActionButton.Scale = new Vector2(0.88f, 0.88f);
            ActionButton.Modulate = new Color("#00f0ff");

            // 2. Regresa suavemente a escala 1.0 y color blanco normal en 0.14 segundos
            tween.TweenProperty(ActionButton, "scale", Vector2.One, 0.14f)
                 .SetTrans(Tween.TransitionType.Back)
                 .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(ActionButton, "modulate", Colors.White, 0.14f);
        }
    }
}