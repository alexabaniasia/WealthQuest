namespace WealthQuest.Services;

public static class QuizMore
{
    // Extra questions. Opts[0] is the correct answer. Each quiz draws 4 at random from all questions.
    public static readonly Dictionary<int, Q[]> Pool = new()
    {
        [1] = new Q[] {
            new("A zero-based budget means...", new[] { "Every dollar gets a job", "You spend nothing", "Your balance is zero", "You skip savings" }, "Income minus planned spending equals zero."),
            new("Which expense is variable?", new[] { "Groceries", "Rent", "Loan payment", "Insurance premium" }, "It changes month to month."),
            new("Paying yourself first means...", new[] { "Saving before you spend", "Buying yourself gifts", "Skipping bills", "Borrowing first" }, "Savings come off the top.")
        },
        [2] = new Q[] {
            new("A checking account is best for...", new[] { "Everyday spending", "Long-term growth", "Buying stocks", "Taking loans" }, "It gives easy access for daily use."),
            new("Why compare APY across banks?", new[] { "A higher APY earns more", "A lower APY is safer", "It sets your fees", "It is your credit limit" }, "Same deposit, more interest."),
            new("An overdraft happens when...", new[] { "You spend more than you have", "You deposit too much", "You close the account", "Interest compounds" }, "It often comes with a fee.")
        },
        [3] = new Q[] {
            new("A hard inquiry happens when...", new[] { "A lender checks your credit for a loan", "You check your own score", "You pay a bill", "You close a card" }, "Many in a short time can lower your score."),
            new("A cosigner is...", new[] { "Someone who shares responsibility for your loan", "A bank teller", "A credit bureau", "A budgeting app" }, "If you miss payments, they owe."),
            new("A secured credit card requires...", new[] { "A cash deposit", "A high income", "No payments", "Two cosigners" }, "The deposit backs your credit limit.")
        },
        [4] = new Q[] {
            new("Which usually grows in value over time?", new[] { "Index funds", "New cars", "Electronics", "Gift cards" }, "Investments tend to appreciate; most goods depreciate."),
            new("Liquidity means...", new[] { "How fast an asset turns into cash", "How risky it is", "How big it is", "Its tax rate" }, "Cash is the most liquid asset."),
            new("An emergency fund is...", new[] { "A liquid asset", "A liability", "A tax", "A loan" }, "It is cash you can reach quickly.")
        },
        [5] = new Q[] {
            new("A dividend is...", new[] { "A share of profits paid to investors", "A trading fee", "A loan", "A tax" }, "Some companies pay profits to shareholders."),
            new("Diversifying reduces...", new[] { "The risk of one holding sinking you", "All taxes", "Fees to zero", "Inflation" }, "Spread your money across many investments."),
            new("Dollar-cost averaging means...", new[] { "Investing a fixed amount regularly", "Buying only at lows", "Selling at highs", "Day trading" }, "It smooths out price swings.")
        },
        [6] = new Q[] {
            new("Withholding is...", new[] { "Tax taken from each paycheck", "A tax refund", "A bank fee", "A deduction" }, "Your employer sends it to the government."),
            new("A tax refund means...", new[] { "You overpaid during the year", "You owe more", "Free bonus money", "A penalty" }, "It's your own money coming back."),
            new("Which can lower taxable income?", new[] { "Retirement contributions", "Shopping", "Streaming subscriptions", "Birthday gifts" }, "Many retirement contributions are deductible.")
        }
    };
}
