using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// Drinks built by hand: pumps counted out, step grades, build order and how quality looks in the glass.
public class HandBuiltDrinkTests
{
    static CupContents NewCup(out GameObject go)
    {
        go = new GameObject("cup");
        return go.AddComponent<CupContents>();
    }

    [Test]
    public void Syrup_CanBePumpedUpToTheLimit_OtherThingsOnlyOnce()
    {
        GameObject go;
        var cup = NewCup(out go);
        try
        {
            for (int i = 0; i < CupContents.MaxPumps; i++)
            {
                Assert.IsTrue(cup.CanAdd(Ingredient.CaramelSyrup), "pump " + (i + 1));
                cup.Add(Ingredient.CaramelSyrup);
            }
            Assert.IsFalse(cup.CanAdd(Ingredient.CaramelSyrup));

            cup.Add(Ingredient.WhippedCream);
            Assert.IsFalse(cup.CanAdd(Ingredient.WhippedCream));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void EveryDrink_FitsTheCup_WithThreePumps()
    {
        GameObject go;
        var cup = NewCup(out go);
        try
        {
            foreach (var r in RecipeBook.All)
            {
                cup.Clear();
                foreach (var i in DrinkGuide.Ordered(RecipeBook.WithPumps(r, 3)))
                {
                    Assert.IsTrue(cup.CanAdd(i), r.Name + ": no room for " + i);
                    cup.Add(i);
                }
            }
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void WithPumps_RepeatsTheSyrup_AndTheOrderAsksForThatMany()
    {
        var caramel = RecipeBook.WithPumps(RecipeBook.ByName("Caramel Latte"), 3);
        Assert.AreEqual(Syrup.Caramel, DrinkSlots.SpecFor(caramel).Syrup);
        Assert.AreEqual(3, DrinkSlots.SpecFor(caramel).Pumps);
        CollectionAssert.Contains(Ingredients.TicketLines(caramel.Steps), "3 pumps caramel");

        var latte = RecipeBook.ByName("Latte");
        Assert.AreSame(latte, RecipeBook.WithPumps(latte, 3), "no syrup, nothing to repeat");
        Assert.AreSame(caramel, RecipeBook.WithPumps(caramel, 1));
    }

    [Test]
    public void TicketLines_GroupRepeats()
    {
        var lines = Ingredients.TicketLines(new[] { Ingredient.EspressoShot, Ingredient.EspressoShot, Ingredient.VanillaSyrup });
        CollectionAssert.AreEqual(new[] { "2x espresso shot", "1 pump vanilla" }, lines);
    }

    [Test]
    public void PumpingTheRightCount_ScoresExact_WrongCountDoesNot()
    {
        var order = RecipeBook.WithPumps(RecipeBook.ByName("Vanilla Latte"), 2);
        var two = new[] { Ingredient.VanillaSyrup, Ingredient.VanillaSyrup, Ingredient.EspressoShot, Ingredient.SteamedMilk };
        var one = new[] { Ingredient.VanillaSyrup, Ingredient.EspressoShot, Ingredient.SteamedMilk };
        Assert.IsTrue(DrinkRating.Rate(two, 1f, order, 0f, 60f).Exact);
        Assert.IsFalse(DrinkRating.Rate(one, 1f, order, 0f, 60f).Exact);
    }

    [Test]
    public void StepGrades_AverageIntoExecution()
    {
        GameObject go;
        var cup = NewCup(out go);
        try
        {
            Assert.AreEqual(1f, cup.Execution, 1e-4f, "nothing graded yet counts as clean");
            cup.Add(Ingredient.EspressoShot);
            cup.RecordStep("Shot", 1f, "golden crema");
            cup.Add(Ingredient.SteamedMilk);
            cup.RecordStep("Milk", 0.5f, "pulled off early, barely warm");
            Assert.AreEqual(0.75f, cup.Execution, 1e-4f);
            Assert.AreEqual(2, cup.Steps.Count);
            Assert.AreEqual("Milk", cup.Steps[1].Step);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void BuildOrderSlip_AddsAnOrderGrade_GoodOrderDoesNot()
    {
        GameObject go;
        var cup = NewCup(out go);
        try
        {
            cup.Add(Ingredient.EspressoShot);
            cup.Add(Ingredient.SteamedMilk);
            cup.Add(Ingredient.CaramelSyrup);      // syrup on top of the milk
            var steps = cup.Steps;
            Assert.AreEqual(1, steps.Count);
            Assert.AreEqual("Order", steps[0].Step);
            Assert.AreEqual(CupContents.OrderSlipQuality, cup.Execution, 1e-4f);

            cup.Clear();
            cup.Add(Ingredient.CaramelSyrup);      // syrup in the bottom
            cup.Add(Ingredient.EspressoShot);
            cup.Add(Ingredient.SteamedMilk);
            Assert.AreEqual(0, cup.Steps.Count);
            Assert.AreEqual(1f, cup.Execution, 1e-4f);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Shade_ShortPullIsPaler_LongPullIsDarker_CleanIsUnchanged()
    {
        Color shot = Ingredients.Colour(Ingredient.EspressoShot);
        Assert.AreEqual(shot, Ingredients.Shade(shot, 0f));

        float h, s, v, hs, ss, vs, hl, sl, vl;
        Color.RGBToHSV(shot, out h, out s, out v);
        Color.RGBToHSV(Ingredients.Shade(shot, -0.6f), out hs, out ss, out vs);
        Color.RGBToHSV(Ingredients.Shade(shot, 0.6f), out hl, out sl, out vl);
        Assert.Greater(vs, v, "short pull lighter");
        Assert.Less(ss, s, "short pull duller");
        Assert.Less(vl, v, "long pull darker");
    }

    [Test]
    public void Rating_CarriesTheSteps_AndNamesTheRoughestOne()
    {
        var latte = RecipeBook.ByName("Latte");
        var steps = new List<StepGrade>
        {
            new StepGrade("Shot", 1f, "golden crema"),
            new StepGrade("Milk", 0.5f, "pulled off early, barely warm"),
        };
        var r = DrinkRating.Rate(latte.Steps, 0.75f, latte, 0f, 60f, steps);
        Assert.AreEqual(2, r.Steps.Count);
        Assert.AreEqual("Milk: pulled off early, barely warm (a bit rough)", r.StandoutStep());
        StringAssert.EndsWith("Milk: pulled off early, barely warm (a bit rough)", r.Reaction());
        Assert.AreEqual("Shot: golden crema (spot on)\nMilk: pulled off early, barely warm (a bit rough)", r.Receipt());

        steps[1] = new StepGrade("Milk", 1f, "silky microfoam");
        r = DrinkRating.Rate(latte.Steps, 1f, latte, 0f, 60f, steps);
        Assert.AreEqual("Shot: golden crema (spot on)", r.StandoutStep(), "all clean: praise the first step");
    }

    [Test]
    public void ShortScoops_StillCount_ButGradeLower()
    {
        Assert.AreEqual(1f, IngredientStation.ScoopQuality(3, 3), 1e-4f);
        Assert.Less(IngredientStation.ScoopQuality(1, 3), IngredientStation.ScoopQuality(2, 3));
        Assert.GreaterOrEqual(IngredientStation.ScoopQuality(0, 3), 0.6f);
    }
}
