using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>What the run was worth, where the lantern waits, and the next goal.</summary>
    public sealed class ResultsView : MonoBehaviour
    {
        private const float SoClose = 0.75f;

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Text title;
        [SerializeField] private Image lanternIcon;
        [SerializeField] private Text lanternText;
        [Tooltip("Height, best chain, coins, braziers, hurled.")]
        [SerializeField] private Text[] values;
        [SerializeField] private Text goalText;
        [SerializeField] private RectTransform goalFill;
        [SerializeField] private float goalWidth;

        public void Fill(ClimbRun run, IReadOnlyList<FallenLantern> waiting)
        {
            // The newest is last. A run without coins leaves none, but an older one may still hang there.
            lanternIcon.enabled = lanternText.enabled = waiting.Count > 0;
            if (waiting.Count > 0) lanternText.text = $"YOUR LANTERN WAITS AT {waiting[waiting.Count - 1].height} M";

            values[0].text = run.Height + " M";
            values[1].text = "X" + run.Hero.LongestChain;
            values[2].text = run.Pot.Banked.ToString();
            values[3].text = run.Stats.PotsAtBraziers.ToString();
            values[4].text = run.Stats.HookKills.ToString(); // whatever the hook defeats is thrown

            NextGoal goal = NextGoal.For(run.Height, run.Tower.Boss, run.Fight != null, tuning);
            title.text = goal.Share >= SoClose ? "SO CLOSE!" : "GOOD CLIMB!";
            goalText.text = "NEXT: " + goal.Words;
            goalFill.sizeDelta = new Vector2(Mathf.Round(goalWidth * goal.Share), goalFill.sizeDelta.y);
        }

        public void ShowCoins(int coins) => values[2].text = coins.ToString();
    }
}
