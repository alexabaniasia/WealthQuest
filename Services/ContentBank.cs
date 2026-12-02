namespace WealthQuest.Services;

public record Classifier(string Left, string Right, (string Text, bool Left)[] Items);

public static class ContentBank
{
    static Scenario S(string p, params (string t, decimal d, int x, string f)[] c) =>
        new(p, c.Select(i => new Choice(i.t, i.d, i.x, i.f)).ToArray());

    // Lessons 2..n of each skill (lesson 1 is the scenario defined in GameStateService)
    static readonly Dictionary<int, Scenario[]> Extra = new()
    {
        [1] = new[] {
            S("Rent is due, but you also want $150 concert tickets. Cash is tight.", ("Pay rent first, skip the concert", 120, 130, "Needs before wants."), ("Buy tickets, pay rent late", -200, 40, "Late fees stacked up."), ("Put rent on a credit card", -150, 50, "Interest on a need adds up fast.")),
            S("The month ends with $400 left over. What now?", ("Send it to your emergency fund", 150, 140, "Pay yourself first."), ("Spend it so it isn't wasted", -200, 30, "Leftovers are for building a cushion."), ("Lend it to a friend, no plan", -100, 50, "Only lend what you can afford to lose.")) },
        [2] = new[] {
            S("You get a $1,000 bonus. Where does it go?", ("High-yield savings with auto-transfer", 200, 140, "Earning interest while you sleep."), ("Checking account, untouched", 10, 70, "Safe, but barely growing."), ("A cash stash at home", -30, 30, "Inflation quietly eats it.")),
            S("Your bank charges $35 per overdraft 'protection'. You...", ("Opt out and set low-balance alerts", 150, 140, "No fees, no surprises."), ("Keep it, overdrafts happen", -105, 40, "Three overdrafts = $105 gone."), ("Ignore the alerts", -70, 30, "Alerts exist for a reason.")) },
        [3] = new[] {
            S("A store offers 0% APR for 12 months on a $1,200 sofa.", ("Pay in full before promo ends", 60, 150, "Free financing, used right."), ("Pay minimums, forget the date", -360, 40, "Deferred interest hit all at once."), ("Skip it and save up first", 100, 120, "No debt, no stress.")),
            S("Your credit score is 640. How do you raise it fastest?", ("Pay on time, lower utilization", 250, 150, "The two biggest score factors."), ("Open 5 new cards at once", -150, 40, "Too many hard inquiries."), ("Close your oldest card", -80, 50, "You shortened your credit history.")),
            S("30-year mortgage at 7% or 15-year at 6.2%? You want the least total interest.", ("15-year (higher payment)", 400, 160, "Far less interest over time."), ("30-year, minimum payments", -150, 70, "Lower payment, much more interest."), ("Interest-only loan", -500, 30, "You build no equity at all.")) },
        [4] = new[] {
            S("A friend pitches a 'guaranteed 40% return' scheme.", ("Walk away: too good to be true", 100, 150, "Guaranteed high returns are a red flag."), ("Invest $1,000", -1000, 20, "Classic Ponzi pattern."), ("Test it with $100", -100, 40, "Still lost money.")),
            S("A $20,000 car or a $20,000 diversified portfolio. Which builds net worth?", ("The portfolio (asset)", 300, 150, "It grows; the car depreciates."), ("The new car", -400, 40, "It loses value the moment you drive off."), ("Lease the car", -300, 50, "Payments, and you own nothing.")) },
        [5] = new[] {
            S("A coworker tips a 'hot stock'. You...", ("Research first, small position", 100, 140, "Due diligence limits damage."), ("Go all-in on the tip", -500, 30, "Never bet it all on a tip."), ("Never invest anything", -50, 50, "Cash loses to inflation.")),
            S("You get a $5,000 windfall. How do you invest?", ("Broad ETFs, spread over months", 300, 150, "Diversified and steady."), ("One meme coin", -1200, 20, "Gambling, not investing."), ("Hold cash for years", -100, 50, "Safe but stagnant.")),
            S("ETF fee 0.05% vs fund fee 1.5%, over 30 years. You...", ("Choose the low-fee ETF", 350, 160, "Fees compound against you."), ("Choose the high-fee fund", -300, 50, "Thousands lost to fees."), ("Pay a stock picker 3%", -450, 30, "Rarely worth it.")) },
        [6] = new[] {
            S("Your employer offers a 401(k) match. You...", ("Contribute enough for the full match", 300, 160, "It's free money."), ("Skip it", -250, 30, "You left free money behind."), ("Contribute 1% only", 50, 70, "Only a fraction of the match.")),
            S("A surprise $5,000 hospital bill arrives. Your protection?", ("Insurance + emergency fund", -300, 150, "You only paid the deductible."), ("No insurance, pay out of pocket", -1500, 40, "Ouch."), ("Crowdfund and hope", -800, 30, "Not a plan.")) },
    };

    public static Scenario For(Skill s, int lesson) =>
        lesson > 0 && Extra.TryGetValue(s.Id, out var l) && lesson - 1 < l.Length ? l[lesson - 1] : s.Scenarios[0];

    public static Classifier? Items(int skillId) => skillId switch
    {
        2 => new("Smart ", "Costly ", new[] { ("4.5% APY, no fees", true), ("$12 monthly maintenance fee", false), ("FDIC-insured account", true), ("$35 overdraft fee habit", false), ("Auto-transfer to savings", true), ("Minimum-balance penalty", false) }),
        3 => new("Smart ", "Costly ", new[] { ("Pay the full statement balance", true), ("Pay only the minimum", false), ("Cash advance at 29% APR", false), ("Keep utilization under 30%", true), ("Autopay on the due date", true), ("Max out every card", false) }),
        4 => new("Asset ", "Liability ", new[] { ("Index fund", true), ("Credit card debt", false), ("Rental property income", true), ("Car loan", false), ("Dividend stocks", true), ("Unused gym membership", false) }),
        6 => new("Deductible ", "Not deductible ", new[] { ("Business software subscription", true), ("Personal vacation", false), ("Home-office supplies for your business", true), ("Groceries", false), ("Business mileage", true), ("Fines & penalties", false) }),
        _ => null,
    };
}
