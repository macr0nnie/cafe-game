using UnityEngine;

/// How a simple station is worked. Each one is its own little verb.
public enum StationVerb
{
    Pour,   // hold, the level rises in the glass, let go at the line
    Scoop,  // tap once per scoop, each one lands in the cup
    Pump,   // tap once per pump; each press is one squirt, count them out by hand
}

/// Adds one ingredient to the held cup, played as Pour, Scoop or Pump.
/// Nothing here can fail: a rough pour is still a pour, it just scores lower.
public class IngredientStation : StationBase
{
    public Ingredient Produces = Ingredient.Milk;
    public string VerbOverride;
    public StationVerb Verb = StationVerb.Pour;

    [Header("Pour")]
    [Tooltip("Where on the ring the line sits; release here for a full portion.")]
    [Range(0.3f, 0.95f)] public float LineAt = 0.72f;
    public float LineTolerance = 0.08f;

    [Header("Scoop")]
    public int Scoops = 3;
    public float IdleTimeout = 2f;

    int _scoops;
    int _pumps;
    bool _squirting;
    float _idle;

    public override Vector2 Band
    {
        get { return Verb == StationVerb.Pour ? CafeUpgrades.Widen(new Vector2(LineAt - LineTolerance, LineAt + LineTolerance), UpgradeTarget.Pour) : Vector2.zero; }
    }

    public override string Hint
    {
        get
        {
            if (Verb == StationVerb.Pour)  return "Hold... let go at the line";
            if (Verb == StationVerb.Scoop) return "Tap E to scoop  (" + _scoops + " / " + Scoops + ")";
            if (Verb == StationVerb.Pump && _pumps > 0) return "Tap E for another pump  (" + _pumps + " so far)";
            return null;
        }
    }

    public override string Prompt(PlayerHands hands)
    {
        if (hands == null || !hands.HasCup) return "Need a cup first";
        if (!hands.Cup.CanAdd(Produces)) return "Already has " + Ingredients.Label(Produces);
        return (string.IsNullOrEmpty(VerbOverride) ? "Add " : VerbOverride + " ")
               + Ingredients.Label(Produces);
    }

    public override bool Makes(Ingredient i) { return i == Produces; }

    public override bool CanInteract(PlayerHands hands)
    {
        return hands != null && hands.HasCup && hands.Cup.CanAdd(Produces);
    }

    public override void Begin(PlayerHands hands)
    {
        base.Begin(hands);
        _scoops = 0;
        _pumps = 0;
        _squirting = false;
        _idle = 0f;
        if (hands == null || !hands.HasCup) return;

        if (Verb == StationVerb.Pour)
            hands.Cup.ShowTargetLine(hands.Cup.LiquidLevel + Ingredients.Volume(Produces));
        else if (Verb == StationVerb.Scoop)
            Scoop(hands);       // the press that started it is the first scoop
        else
            StartSquirt();      // and the first pump
    }

    void StartSquirt()
    {
        _squirting = true;
        _idle = 0f;
        Progress = 0f;
        // Each further pump is a fresh press, so the pump head's press clip plays again.
        if (_pumps > 0) CafeEvents.RaiseInteractionStarted(this);
    }

    void Scoop(PlayerHands hands)
    {
        _scoops++;
        _idle = 0f;
        Progress = (float)_scoops / Mathf.Max(1, Scoops);
        hands.Cup.SetPour(Produces, Ingredients.Volume(Produces) * Progress);
    }

    public override bool Tick(PlayerHands hands, bool held, bool pressed, float dt)
    {
        if (hands == null || !hands.HasCup) { End(hands, Progress); return true; }
        float vol = Ingredients.Volume(Produces);

        switch (Verb)
        {
            case StationVerb.Pour:
                if (!held) { End(hands, Progress); return true; }
                Progress = Mathf.Min(1f, Progress + dt / Mathf.Max(0.01f, Duration));
                hands.Cup.SetPour(Produces, vol * Portion(Progress, LineAt));
                if (Progress >= 1f) { End(hands, 1f); return true; }
                return false;

            case StationVerb.Scoop:
                if (pressed) Scoop(hands);
                else _idle += dt;
                if (_scoops >= Scoops || _idle > IdleTimeout) { End(hands, Progress); return true; }
                return false;

            default: // Pump: each press is one squirt, committed as its own pump
                if (_squirting)
                {
                    Progress = Mathf.Min(1f, Progress + dt / Mathf.Max(0.01f, Duration));
                    hands.Cup.SetPour(Produces, vol * Progress);
                    if (Progress < 1f) return false;
                    hands.Cup.CommitPour();
                    _pumps++;
                    _squirting = false;
                    // Things that only go in once (cream, foam) are done after the first squirt.
                    if (!hands.Cup.CanAdd(Produces)) { End(hands, 1f); return true; }
                    return false;
                }
                if (pressed) StartSquirt();
                else _idle += dt;
                if (_idle > IdleTimeout) { End(hands, 1f); return true; }
                return false;
        }
    }

    public override void End(PlayerHands hands, float t01)
    {
        if (hands != null && hands.HasCup)
        {
            var cup = hands.Cup;
            cup.HideTargetLine();

            if (Verb == StationVerb.Pour)
            {
                // A tap and release is a change of mind, not a pour.
                if (cup.PourAmount > Ingredients.Volume(Produces) * 0.15f)
                {
                    cup.CommitPour();
                    var band = Band;
                    string note = t01 < band.x ? "a little under the line"
                                : t01 <= band.y ? "right on the line" : "over the line, generous";
                    cup.RecordStep(StepName(), BandQuality(t01, band), note);
                    CafeMessage.Show(char.ToUpper(note[0]) + note.Substring(1), 2.2f);
                }
            }
            else if (Verb == StationVerb.Scoop)
            {
                if (_scoops > 0)
                {
                    cup.CommitPour();
                    bool full = _scoops >= Scoops;
                    string note = full ? "a full measure" : "only " + _scoops + " of " + Scoops + " scoops";
                    cup.RecordStep(StepName(), ScoopQuality(_scoops, Scoops), note);
                    if (!full) CafeMessage.Show("Only " + _scoops + " scoop" + (_scoops == 1 ? "" : "s") + " - it will do");
                }
            }
            else if (_squirting) cup.CancelPour();   // walked off mid-squirt: that pump never landed
        }
        base.End(hands, t01);
    }

    string StepName()
    {
        string l = Ingredients.Label(Produces);
        return char.ToUpper(l[0]) + l.Substring(1);
    }

    /// A short measure is still a drink, just a thinner one.
    public static float ScoopQuality(int scoops, int wanted)
    {
        return Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((float)scoops / Mathf.Max(1, wanted)));
    }
}
