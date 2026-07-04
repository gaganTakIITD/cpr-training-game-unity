using System;
using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// DRS ABCD emergency response step sequence for tutorial mode.
    /// </summary>
    public class CPRStepSequence : MonoBehaviour
    {
        [Serializable]
        public struct Step
        {
            public string id;
            [TextArea(2, 4)] public string instruction;
            public KeyCode confirmKey;
        }

        [SerializeField] private Step[] steps =
        {
            new Step { id = "D", instruction = "Check for DANGER — ensure the scene is safe.", confirmKey = KeyCode.E },
            new Step { id = "R", instruction = "Check RESPONSE — tap shoulders and shout \"Are you okay?\"", confirmKey = KeyCode.E },
            new Step { id = "S", instruction = "SEND for help — call emergency services or ask someone to call.", confirmKey = KeyCode.E },
            new Step { id = "A", instruction = "Open AIRWAY — head tilt, chin lift.", confirmKey = KeyCode.E },
            new Step { id = "B", instruction = "Check BREATHING — look, listen, feel for 10 seconds.", confirmKey = KeyCode.E },
            new Step { id = "C", instruction = "Begin CPR — 30 compressions at 100–120/min, 5–6 cm depth.", confirmKey = KeyCode.E }
        };

        private int currentStepIndex = -1;
        private bool tutorialActive;

        public int CurrentStepIndex => currentStepIndex;
        public bool IsComplete => tutorialActive && currentStepIndex >= steps.Length;
        public Step CurrentStep => currentStepIndex >= 0 && currentStepIndex < steps.Length ? steps[currentStepIndex] : default;

        public event Action<Step, int> OnStepChanged;
        public event Action OnTutorialComplete;

        private void Update()
        {
            if (!tutorialActive || currentStepIndex < 0 || currentStepIndex >= steps.Length)
                return;

            Step step = steps[currentStepIndex];
            if (Input.GetKeyDown(step.confirmKey))
                AdvanceStep();
        }

        public void BeginTutorial()
        {
            tutorialActive = true;
            currentStepIndex = 0;
            OnStepChanged?.Invoke(steps[0], 0);
        }

        public void AdvanceStep()
        {
            if (!tutorialActive)
                return;

            currentStepIndex++;

            if (currentStepIndex >= steps.Length)
            {
                tutorialActive = false;
                OnTutorialComplete?.Invoke();
                CPRGameManager.Instance?.StartSession();
                return;
            }

            OnStepChanged?.Invoke(steps[currentStepIndex], currentStepIndex);
        }

        public void Reset()
        {
            tutorialActive = false;
            currentStepIndex = -1;
        }
    }
}
