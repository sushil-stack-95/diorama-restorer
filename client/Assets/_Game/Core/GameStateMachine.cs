using System;
using System.Collections.Generic;
using UnityEngine;

namespace DioramaRestorer.Core
{
    public enum GameState
    {
        Boot,
        ShelfSelect,
        Tutorial,
        InspectOrbit,
        SurfaceRestoration,
        MicroPuzzle,
        PartAssembly,
        CompletionShowcase,
        Paused
    }

    public enum RestorationTool
    {
        OrbitLock,
        SoftBrush,      // R channel: attenuates dust (1 -> 0)
        RustScraper,    // G channel: attenuates rust/grime (1 -> 0)
        SpongePolish,   // B channel: raises polish/smoothness (0 -> 1)
        PaintTouchUp,   // A channel: restores primary base color coat (0 -> 1)
        PuzzleTool      // WD-40 / heat gun / screwdriver unlock
    }

    /// <summary>
    /// Central runtime state machine with a true interrupt stack (SDD v1.1 §1.1 + QA-009 fix).
    /// Pausing inside MicroPuzzle now reliably resumes MicroPuzzle instead of dropping it.
    /// </summary>
    public sealed class GameStateMachine : MonoBehaviour
    {
        [SerializeField] private GameState currentState = GameState.Boot;
        private readonly Stack<GameState> _interruptStack = new();

        public GameState CurrentState => currentState;
        public RestorationTool ActiveTool { get; private set; } = RestorationTool.SoftBrush;

        public event Action<GameState, GameState> OnStateChanged;
        public event Action<RestorationTool> OnToolChanged;

        public bool TransitionTo(GameState next)
        {
            if (next == currentState) return false;

            if (next == GameState.Paused || next == GameState.MicroPuzzle)
            {
                _interruptStack.Push(currentState);
            }
            else if (currentState != GameState.Paused && currentState != GameState.MicroPuzzle)
            {
                _interruptStack.Clear();
            }

            GameState prev = currentState;
            currentState = next;
            OnStateChanged?.Invoke(prev, next);
            return true;
        }

        public void ResumePreviousState()
        {
            GameState target = _interruptStack.Count > 0 ? _interruptStack.Pop() : GameState.InspectOrbit;
            GameState prev = currentState;
            if (prev == target) return;
            currentState = target;
            OnStateChanged?.Invoke(prev, target);
        }

        public void SetTool(RestorationTool tool)
        {
            if (ActiveTool == tool) return;
            ActiveTool = tool;
            OnToolChanged?.Invoke(tool);

            if (tool == RestorationTool.OrbitLock && currentState == GameState.SurfaceRestoration)
            {
                TransitionTo(GameState.InspectOrbit);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && currentState != GameState.Paused && currentState != GameState.Boot)
            {
                TransitionTo(GameState.Paused);
            }
            else if (!pauseStatus && currentState == GameState.Paused)
            {
                ResumePreviousState();
            }
        }
    }
}
