using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Flames, coins, height, chain, Heat, pot, boss bar and short notes. Text only changes when its number does.</summary>
    public sealed class ToyHud : MonoBehaviour
    {
        private const float NoteTime = 1.1f;
        private const float CoinRate = 5f;
        private const float WickNoteTime = 2f;
        private const float FloorNoteTime = 1.5f;
        private const float LostFlameTime = 0.6f;
        private const float LostFlameRate = 10f;
        private const float NewFlameTime = 0.5f;
        private const float NewFlameHop = 4f;
        private const float NoteY = -53f;
        private const float FlameRow = 13f;
        private const float FightNoteY = -4f; // in place of the boss's name, because any lower it hides his eyes
        private const float IconGap = 11f;
        private const int Small = 8, Title = 16; // the font at one and two times its size
        private static readonly Color32 Gold = new(0xFF, 0xC1, 0x3D, 255);       // E3
        private static readonly Color32 Plain = new(0xFF, 0xEA, 0xCD, 255);      // W6
        private static readonly Color32 Danger = new(0xFF, 0x3D, 0x66, 255);     // F3

        [Tooltip("The second half stands in a row of its own.")]
        [SerializeField] private Image[] flames;
        [Tooltip("Moves down when a run starts with a second row of flames.")]
        [SerializeField] private RectTransform[] belowFlames;
        [SerializeField] private Sprite flameLit;
        [SerializeField] private Sprite flameLost;
        [SerializeField] private Text coinText;
        [SerializeField] private Text heightText;
        [SerializeField] private Text chainText;
        [SerializeField] private Text heatText;
        [SerializeField] private Text potText;
        [SerializeField] private Text noteText;
        [Tooltip("Only for what he got to keep a while: a wick, a fusion, a lantern.")]
        [SerializeField] private Text noteDetail;
        [SerializeField] private Image noteIcon;
        [Tooltip("In the order of the Wick enum.")]
        [SerializeField] private Sprite[] wickIcons;
        [Tooltip("In the order of the LanternKind enum.")]
        [SerializeField] private Sprite[] lanternIcons;
        [SerializeField] private Sprite fusionIcon;
        [SerializeField] private ClimbTuning tuning;

        [Header("Boss")]
        [SerializeField] private GameObject bossBar;
        [SerializeField] private RectTransform bossFill;
        [SerializeField] private Text bossName;
        [SerializeField] private float bossWidth;
        [Tooltip("Chain and Heat. On a small screen they would cover the ring on the boss, so a fight hides them.")]
        [SerializeField] private GameObject middle;

        private int _coins, _height, _chain, _heat, _pot, _notes;
        private int _toBeat;
        private float _noteLeft;
        private int _flames;
        private float _sinceLost, _sinceNew;
        private float[] _flameY;
        private bool _hint;
        private bool _lowered;

        private void Awake() => _flameY = System.Array.ConvertAll(flames, flame => flame.rectTransform.anchoredPosition.y);

        /// <param name="best">His best height before this run, or 0.</param>
        public void Begin(ClimbRun run, int best)
        {
            _toBeat = best > 0 ? best : int.MaxValue;
            bool twoRows = run.MostFlames > flames.Length / 2;
            if (twoRows != _lowered)
                foreach (RectTransform part in belowFlames) part.anchoredPosition += (twoRows ? Vector2.down : Vector2.up) * FlameRow;
            _lowered = twoRows;

            _flames = run.Flames;
            _sinceLost = LostFlameTime;
            _sinceNew = NewFlameTime;
            _coins = 0;
            coinText.text = "0";
            _height = _chain = _heat = _pot = -1;
            _notes = run.NoteCount;
            _noteLeft = 0f;
            _hint = run.Opening; // nothing on the screen shows that the phone itself steers
            noteText.text = _hint ? "TILT TO MOVE" : "";
            noteText.color = Plain;
            noteText.fontSize = Small;
            noteDetail.text = "";
            noteIcon.enabled = false;
        }

        public void Draw(ClimbRun run)
        {
            _sinceLost = run.Flames < _flames ? 0f : _sinceLost + Time.deltaTime;
            _sinceNew = run.Flames > _flames ? 0f : _sinceNew + Time.deltaTime;
            _flames = run.Flames;
            float hop = Mathf.Round(NewFlameHop * Mathf.Sin(Mathf.Clamp01(_sinceNew / NewFlameTime) * Mathf.PI));
            bool blink = _sinceLost < LostFlameTime && Mathf.Repeat(_sinceLost * LostFlameRate, 2f) >= 1f;
            for (int i = 0; i < flames.Length; i++)
            {
                flames[i].sprite = i < _flames || blink && i == _flames ? flameLit : flameLost;
                flames[i].enabled = i < run.MostFlames;
                RectTransform place = flames[i].rectTransform;
                place.anchoredPosition = new Vector2(place.anchoredPosition.x, _flameY[i] + (i == _flames - 1 ? hop : 0f));
            }
            // One coin counts at once, a pot runs in.
            int more = Mathf.CeilToInt((run.Pot.Banked - _coins) * Time.deltaTime * CoinRate);
            if (Changed(ref _coins, Mathf.Min(run.Pot.Banked, _coins + Mathf.Max(1, more)))) coinText.text = _coins.ToString();
            if (Changed(ref _height, run.Height)) heightText.text = _height + " M";
            if (Changed(ref _chain, run.Hero.Chain)) chainText.text = _chain > 0 ? "X" + _chain : "";
            if (Changed(ref _heat, (int)run.Heat)) heatText.text = run.Heat == Heat.Cold ? "" : run.Heat.ToString().ToUpperInvariant();
            if (Changed(ref _pot, run.Pot.Held)) potText.text = _pot > 0 ? "POT " + _pot : "";

            bool fighting = run.Fight != null;
            bossBar.SetActive(fighting);
            middle.SetActive(!fighting);
            if (fighting) bossName.text = "THE " + run.Fight.Name.ToUpperInvariant();
            noteText.rectTransform.anchoredPosition = new Vector2(0f, fighting ? FightNoteY : NoteY);
            if (fighting) bossFill.sizeDelta = new Vector2(Mathf.Max(1f, Mathf.Round(bossWidth * run.Fight.HealthShare)), bossFill.sizeDelta.y);

            if (_hint && run.Started)
            {
                _hint = false;
                noteText.text = "";
            }
            if (Changed(ref _notes, run.NoteCount))
            {
                noteText.text = Words(run);
                noteText.color = run.Note is NoteKind.PotLost or NoteKind.RopeBounced or NoteKind.Stolen ? Danger : run.Note is NoteKind.Singed or NoteKind.LetGo or NoteKind.NewFloor ? Plain : Gold;
                (string detail, Sprite icon) = Gift(run);
                noteText.fontSize = run.Note == NoteKind.NewFloor || icon != null ? Title : Small;
                noteDetail.text = detail;
                noteIcon.enabled = icon != null;
                noteIcon.sprite = icon;
                if (icon != null) noteIcon.rectTransform.sizeDelta = icon.rect.size;
                noteIcon.rectTransform.anchoredPosition = new Vector2(-Mathf.Round(noteText.preferredWidth / 2f) - IconGap, noteIcon.rectTransform.anchoredPosition.y);
                _noteLeft = run.Note is NoteKind.WickLit or NoteKind.Fused or NoteKind.Borrowed ? WickNoteTime : run.Note == NoteKind.NewFloor ? FloorNoteTime : NoteTime;
            }
            else if (run.Height > _toBeat && _noteLeft <= 0f && !fighting)
            {
                _toBeat = int.MaxValue; // once a run
                noteText.text = "NEW BEST!";
                noteText.color = Gold;
                noteText.fontSize = Title;
                noteDetail.text = "";
                noteIcon.enabled = false;
                _noteLeft = FloorNoteTime;
            }
            bossName.enabled = _noteLeft <= 0f;
            if (_noteLeft <= 0f) return;
            _noteLeft -= Time.deltaTime;
            if (_noteLeft > 0f) return;
            noteText.text = noteDetail.text = "";
            noteIcon.enabled = false;
        }

        /// <summary>What it does and its picture. Nothing for a note about one moment.</summary>
        private (string, Sprite) Gift(ClimbRun run) => run.Note switch
        {
            NoteKind.WickLit => (WickWords.Effect(run.NoteWick, tuning).Replace('\n', ' '), wickIcons[(int)run.NoteWick]),
            NoteKind.Fused => (WickWords.Effect(run.NoteFusion), fusionIcon),
            NoteKind.Borrowed => (LanternWords.Sparks(run.Lantern.Kind) + ", THIS FLOOR", lanternIcons[(int)run.Lantern.Kind]),
            _ => ("", null)
        };

        private static string Words(ClimbRun run) => run.Note switch
        {
            NoteKind.NewFloor => run.Floor.name.ToUpperInvariant(),
            NoteKind.BossBeaten => run.Tower.Boss.Name.ToUpperInvariant() + " BEATEN +" + run.NoteCoins,
            NoteKind.Brazier => (run.Wicks.Has(Wick.ShortFuse) ? "BRAZIER X4 +" : "BRAZIER X2 +") + run.NoteCoins,
            NoteKind.Borrowed => LanternWords.Name(run.Lantern.Kind),
            NoteKind.Fused => WickWords.Name(run.NoteFusion) + "!",
            _ => Words(run.Note, run.NoteCoins, run.NoteWick)
        };

        private static string Words(NoteKind note, int coins, Wick wick) => note switch
        {
            NoteKind.Banked => "BANKED " + coins,
            NoteKind.PotLost => "POT LOST -" + coins,
            NoteKind.HurlHit => "HURL +" + coins,
            NoteKind.Treasure => "TREASURE +" + coins,
            NoteKind.FallenLantern => "LANTERN +" + coins,
            NoteKind.ToppleHit => "CRUSH +" + coins,
            NoteKind.Singed => "SINGED! +" + coins,
            NoteKind.SecretDoor => "SECRET DOOR +" + coins,
            NoteKind.WickLit => WickWords.Name(wick),
            NoteKind.CandleSpent => "SPARE CANDLE!",
            NoteKind.SecondWind => "SECOND WIND!",
            NoteKind.Stolen => "STOLEN -" + coins,
            NoteKind.LetGo => "TOO EARLY!",
            NoteKind.Candle => coins > 0 ? "FULL! +" + coins : "+1 FLAME",
            _ => "ROPE BLOCKED"
        };

        private static bool Changed(ref int shown, int now)
        {
            if (shown == now) return false;
            shown = now;
            return true;
        }
    }
}
