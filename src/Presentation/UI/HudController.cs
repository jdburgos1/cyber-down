using Godot;
using System;
using System.Collections.Generic;
using CyberDown.Playbook;

namespace CyberDown.UI
{
    public partial class HudController : CanvasLayer
    {
        [Export] public Label ScoreLabel { get; set; }
        [Export] public Label DownLabel { get; set; }
        [Export] public Label ClockLabel { get; set; }
        [Export] public Label StatusBanner { get; set; }

        [Export] public Control PreSnapPanel { get; set; }
        [Export] public Control PatChoicePanel { get; set; } // Panel Punto Extra (+1) vs 2 Puntos (+2)

        // Eventos hacia PlayManager para mantener desacoplada la UI
        public event Action<int> OnPlaySelected;
        public event Action OnSnapRequested;
        public event Action OnFieldGoalRequested;
        public event Action OnExtraPointKickRequested;
        public event Action OnTwoPointConversionRequested;

        public override void _Ready()
        {
            if (PatChoicePanel != null)
                PatChoicePanel.Visible = false;
        }

        public void UpdateScoreboard(int playerScore, int cpuScore, string downText, string clockText)
        {
            if (ScoreLabel != null)
                ScoreLabel.Text = $"LOCAL {playerScore}  -  {cpuScore} CPU";

            if (DownLabel != null)
                DownLabel.Text = downText;

            if (ClockLabel != null)
                ClockLabel.Text = clockText;
        }

        public void ShowBanner(string message)
        {
            if (StatusBanner != null)
            {
                StatusBanner.Text = message;
                StatusBanner.Visible = !string.IsNullOrEmpty(message);
            }
        }

        public void SetPreSnapVisible(bool visible)
        {
            if (PreSnapPanel != null)
                PreSnapPanel.Visible = visible;
        }

        public void ShowPatDecision(bool visible)
        {
            if (PatChoicePanel != null)
                PatChoicePanel.Visible = visible;
        }

        // Métodos conectables desde señales Pressed() de los botones en Godot
        public void _OnPlay1Pressed() => OnPlaySelected?.Invoke(0);
        public void _OnPlay2Pressed() => OnPlaySelected?.Invoke(1);
        public void _OnPlay3Pressed() => OnPlaySelected?.Invoke(2);
        public void _OnSnapPressed() => OnSnapRequested?.Invoke();
        public void _OnFieldGoalPressed() => OnFieldGoalRequested?.Invoke();
        public void _OnPatKickPressed() => OnExtraPointKickRequested?.Invoke();
        public void _OnTwoPointPressed() => OnTwoPointConversionRequested?.Invoke();
    }
}