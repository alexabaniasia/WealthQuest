namespace WealthQuest.Services;

public record Q(string Text, string[] Opts, string Why);   // Opts[0] is always the correct answer (shuffled on screen)
public record Card(string Emoji, string Title, string Body);

public static class LearnBank
{
    static Q A(string t, string a, string b, string c, string d, string w) => new(t, new[] { a, b, c, d }, w);
    static Card C(string e, string t, string b) => new(e, t, b);

    static readonly Dictionary<int, Card[]> Cards = new()
    {
        [1] = new[] { C("pie", "The 50/30/20 rule", "Split take-home pay: 50% needs, 30% wants, 20% savings and debt. It's a simple starting point."),
                      C("shield", "Pay yourself first", "Move savings out the moment you're paid. Aim for an emergency fund of 3 to 6 months of expenses."),
                      C("book", "Track your cash flow", "If money in beats money out, your cash flow is positive. Tracking shows where it leaks.") },
        [2] = new[] { C("up", "Compound interest", "Interest earns interest. APY tells you the yearly return including that compounding."),
                      C("alert", "Fees eat savings", "A $12 monthly fee costs $144 a year. Pick no-fee accounts and opt out of overdraft traps."),
                      C("landmark", "Safe and high-yield", "Deposit insurance protects your money, and high-yield savings pay far more than regular accounts.") },
        [3] = new[] { C("book", "What is APR?", "Annual Percentage Rate is the yearly cost of borrowing. A 24% APR card makes debt grow fast."),
                      C("bars", "Your credit score", "Payment history and low utilization matter most. Late payments hurt the most."),
                      C("card", "Minimum payments", "Paying only the minimum keeps you in debt for years. Pay the full balance when you can."),
                      C("home", "Loan length", "Longer loans mean lower payments but much more interest. Shorter loans cost less overall.") },
        [4] = new[] { C("scale", "Assets vs liabilities", "Assets put money in your pocket (investments, rentals). Liabilities take it out (loans, debt)."),
                      C("coins", "Net worth", "Net worth = assets minus liabilities. Rich people grow assets and shrink liabilities."),
                      C("leaf", "Passive income", "Dividends and rent earn without daily work. Diversify so one failure doesn't sink you.") },
        [5] = new[] { C("landmark", "Stocks and ETFs", "A stock is a slice of a company. An ETF is a basket of many, giving instant diversification."),
                      C("up", "Bulls and bears", "Bull markets rise, bear markets fall. Both are normal; panic selling locks in losses."),
                      C("percent", "Fees compound too", "A 1.5% fund fee versus 0.05% can cost tens of thousands over 30 years."),
                      C("clock", "Time in the market", "Steady investing in broad funds beats chasing hot tips and timing the market.") },
        [6] = new[] { C("file", "Tax on side income", "Side-hustle money is taxable. Set aside about 25% so April isn't a shock."),
                      C("file", "Deductions", "Real business expenses reduce taxable income. Keep receipts to prove them."),
                      C("shield", "Protect your wealth", "Insurance covers huge surprise costs, and a 401(k) match is free money. Grab it.") },
    };

    public static Card CardFor(int skillId, int lesson) =>
        Cards.TryGetValue(skillId, out var c) ? c[Math.Min(lesson, c.Length - 1)] : new("", "Quick tip", "Make decisions that grow your net worth.");

    public static readonly Dictionary<int, Q[]> Quizzes = new()
    {
        [1] = new[] {
            A("In the 50/30/20 rule, what does the 20% cover?", "Savings and debt repayment", "Rent", "Entertainment", "Groceries", "20% builds your future: savings and paying down debt."),
            A("Which of these is a 'need'?", "Groceries", "Streaming service", "Concert tickets", "New sneakers", "Food is essential; the rest are wants."),
            A("Cash flow is positive when...", "Income is higher than expenses", "Expenses beat income", "You use credit", "You own assets", "Positive cash flow means money left over."),
            A("A smart first step in budgeting is...", "Track where your money goes", "Cut out all fun", "Open a credit card", "Invest everything", "You can't fix what you don't measure."),
            A("A good emergency fund covers...", "3 to 6 months of expenses", "One week", "$50", "Nothing", "It protects you from job loss or surprise bills.") },
        [2] = new[] {
            A("APY measures...", "Yearly interest including compounding", "A monthly fee", "A loan rate", "Insurance cost", "APY shows what you really earn in a year."),
            A("Deposit insurance (like FDIC) protects...", "Your bank deposits up to a limit", "Your credit score", "Your stocks", "Your loans", "Banks can fail; insured deposits are covered."),
            A("How do you avoid monthly maintenance fees?", "Choose a no-fee account", "Overdraw often", "Ignore statements", "Close it monthly", "Fees are optional when you pick the right account."),
            A("Where should an emergency fund live?", "A high-yield savings account", "A single stock", "Under the mattress", "Crypto", "Safe, accessible, and earning interest."),
            A("Compound interest means you earn interest on...", "Your balance and past interest", "Principal only", "Fees", "Nothing", "Growth snowballs over time.") },
        [3] = new[] {
            A("APR stands for...", "Annual Percentage Rate", "Average Payment Rate", "Annual Payment Return", "Applied Principal Rate", "It's the yearly cost of borrowing."),
            A("Best way to avoid credit card interest?", "Pay the full balance monthly", "Pay the minimum", "Take cash advances", "Skip payments", "No balance carried means no interest."),
            A("Credit utilization is best kept under...", "30%", "90%", "100%", "60%", "Using less of your limit looks responsible."),
            A("What hurts your credit score the most?", "Late payments", "Checking your own score", "Paying on time", "Having old accounts", "Payment history is the biggest factor."),
            A("A longer mortgage term usually means...", "Lower payment but more total interest", "Higher payment, less interest", "No interest", "A free house", "Time costs money when borrowing.") },
        [4] = new[] {
            A("An asset is something that...", "Puts money in your pocket", "Takes money out", "Is always a house", "Is a loan", "Assets generate or hold value."),
            A("Net worth equals...", "Assets minus liabilities", "Income minus taxes", "Savings only", "Debts only", "It's what you own minus what you owe."),
            A("Which one is a liability?", "A car loan", "An index fund", "Rental income", "A savings account", "Debts you owe are liabilities."),
            A("Which is passive income?", "Rental income", "Your salary", "Overtime pay", "A one-time gift", "It's earned without daily work."),
            A("Diversification means...", "Spreading money across investments", "Putting everything in one stock", "Selling everything", "Avoiding investing", "It limits the damage of any single loss.") },
        [5] = new[] {
            A("A stock is...", "A share of ownership in a company", "A loan to a company", "A savings account", "Insurance", "Shareholders own part of the business."),
            A("An ETF is...", "A basket of investments traded like a stock", "A single stock", "A bank account", "A loan", "One purchase, many holdings."),
            A("A bull market means prices are...", "Rising", "Falling", "Flat", "Closed", "Bulls thrust upward; bears swipe down."),
            A("Best for long-term beginners?", "Low-fee diversified index funds", "One hot stock", "Day trading", "Options", "Boring and broad usually wins."),
            A("Why do investment fees matter?", "They compound against you", "They don't", "Only for stocks", "They're tax-free", "Small percentages become huge over decades.") },
        [6] = new[] {
            A("A tax deduction...", "Reduces your taxable income", "Is a penalty", "Is always a refund", "Is interest", "Lower taxable income, lower tax."),
            A("An employer 401(k) match is...", "Free extra compensation", "A loan", "A tax", "A fee", "Always take the full match."),
            A("A self-employed person should set aside about...", "25 to 30% for taxes", "0%", "5%", "90%", "No employer is withholding for you."),
            A("Why keep receipts?", "To prove deductible expenses", "To look organized", "Banks require them", "No reason", "No proof, no deduction."),
            A("Insurance protects you from...", "Large unexpected costs", "Paying taxes", "Inflation", "Interest", "It trades a small cost for protection from a big one.") },
    };
}
