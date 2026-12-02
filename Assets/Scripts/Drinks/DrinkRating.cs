using System.Collections.Generic;

/// A customer's verdict on the drink they were handed, scored on the slot model:
/// accuracy (right drink) and execution (made well) stay separate, then become stars.
public class DrinkRating
{
    public List<SlotResult> Slots;
    public float Accuracy;
    public float Execution;
    public int Stars;
    public int Tips;
    public string Headline;
    /// Each graded step, in the order they were done, for the receipt.
    public List<StepGrade> Steps = new List<StepGrade>();

    public bool Exact { get { return Accuracy >= 0.999f; } }

    public static DrinkRating Rate(IEnumerable<Ingredient> made, float execution, Recipe ordered,
                                   float secondsWaited, float parSeconds,
                                   IEnumerable<StepGrade> steps = null)
    {
        var r = new DrinkRating();
        r.Slots = DrinkScore.Compare(DrinkSlots.FromIngredients(made), DrinkSlots.SpecFor(ordered));
        r.Accuracy = DrinkScore.Accuracy(r.Slots);
        r.Execution = execution;
        r.Stars = DrinkScore.Stars(r.Accuracy, execution);
        r.Tips = DrinkScore.Payout(r.Stars, secondsWaited, parSeconds);
        r.Headline = DrinkScore.Headline(r.Slots, execution);
        if (steps != null) r.Steps.AddRange(steps);
        return r;
    }

    /// What the customer says, in words and numbers so it never relies on colour.
    public string Reaction()
    {
        string mood = Stars >= 5 ? "Perfect!" : Stars == 4 ? "Lovely!" : Stars == 3 ? "Pretty good" : "Hmm, okay";
        string text = mood + "\n" + Stars + " / 5 stars\n" + Headline;
        string step = StandoutStep();
        return step == null ? text : text + "\n" + step;
    }

    /// The step worth mentioning: the roughest one if any was rough, else the best one.
    public string StandoutStep()
    {
        if (Steps.Count == 0) return null;
        var pick = Steps[0];
        foreach (var s in Steps) if (s.Quality < pick.Quality) pick = s;
        if (pick.Quality >= 0.95f)
            foreach (var s in Steps) if (!string.IsNullOrEmpty(s.Note)) { pick = s; break; }
        return pick.Line;
    }

    /// Every graded step, one per line.
    public string Receipt()
    {
        var lines = new List<string>();
        foreach (var s in Steps) lines.Add(s.Line);
        return string.Join("\n", lines.ToArray());
    }
}
