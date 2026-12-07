using Microsoft.JSInterop;
using WealthQuest.Models;

namespace WealthQuest.Services;

public record Choice(string Text, decimal Delta, int Xp, string Feedback);
public record Scenario(string Prompt, Choice[] Choices);
public record Skill(int Id, string Name, string Emoji, string Tint, int Lessons, string Activity, Scenario[] Scenarios);
public record Player(string Name, string Avatar, int Level, decimal Balance, bool IsMe = false);
public record Stock(string Symbol, string Name, string Emoji, decimal Price, decimal Prev, decimal Vol);
public record Badge(string Emoji, string Name, string Desc, Func<GameStateService, bool> Unlocked);
public record ActivityItem(string Title, decimal Amount, string Category);

public class GameStateService
{
    public const int XpPerLevel = 1500;
    public static readonly int[] DailyRewards = { 100, 100, 100, 250, 250, 250, 500 };
    readonly SupabaseFinanceService _db;
    readonly Dictionary<int, HashSet<int>> _done = new();
    readonly List<Player> _others = new()
    {
        new("Maya Cruz", "", 12, 48200), new("Dev Patel", "", 9, 31750), new("Luna Reyes", "", 8, 22900),
        new("Kai Tan", "", 6, 15400), new("Zoe Lim", "", 4, 9800),
    };

    public event Action? OnChange;
    public string Username { get; private set; } = "Alex";
    public decimal VirtualBalance { get; private set; } = 12450;
    public int Xp { get; private set; } = 9450;
    public int StreakDays { get; private set; } = 5;
    public DateTime LastClaimUtc { get; private set; } = DateTime.UtcNow.AddDays(-1);
    public List<Player> Leaderboard { get; private set; } = new();
    public List<ActivityItem> Activity { get; } = new()
    {
        new("Stock Dividend", 450, "investing"), new("Impulse Purchase", -120, "spending"), new("Level 7 reached", 0, "badge"),
    };

    public string? LoadError { get; private set; }
    public string? SaveError { get; private set; }
    public bool Loaded { get; private set; }
    bool Saving => _db.Active && Loaded;   // never write to Supabase until the real profile has loaded
    HashSet<string> _seen = new();
    public string? Celebrate { get; private set; }
    public bool SessionExpired { get; private set; }
    public void ClearCelebrate() { Celebrate = null; OnChange?.Invoke(); }
    void SeedBadges() => _seen = Badges.Where(b => b.Unlocked(this)).Select(b => b.Name).ToHashSet();
    public string Avatar { get; private set; } = "violet";
    public static readonly string[] AvatarColors = { "violet", "emerald", "rose", "amber", "sky", "slate" };
    public static string AvatarClass(string? k) => k switch
    {
        "emerald" => "bg-emerald-200 text-emerald-700", "rose" => "bg-rose-200 text-rose-700", "amber" => "bg-amber-200 text-amber-700",
        "sky" => "bg-sky-200 text-sky-700", "slate" => "bg-slate-200 text-slate-700", _ => "bg-violet-200 text-violet-700"
    };
    public async Task<string?> UpdateProfile(string name, string avatar)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[A-Za-z0-9_]{3,16}$")) return "Username must be 3 to 16 letters, numbers or underscores.";
        if (_db.Active && Loaded)
        {
            try { await _db.SaveProfile(Snapshot(name, avatar)); }
            catch (Exception e) { return e.Message.Contains("23505") || e.Message.Contains("duplicate") ? "That username is already taken." : "Couldn't save. Check your connection."; }
        }
        Username = name; Avatar = avatar; Resort(); OnChange?.Invoke(); return null;
    }
    public Task DeleteAccount() => _db.DeleteAccount();
    public int Level => Xp / XpPerLevel + 1;
    public int LevelProgress => Xp % XpPerLevel * 100 / XpPerLevel;
    public double GoalPercent => Math.Min(100, (double)NetWorth / 1_000_000 * 100);
    public TimeSpan Offset { get; private set; }                       // player's local time zone, read from the browser
    public DateTime LocalToday => (DateTime.UtcNow + Offset).Date;
    public bool ClaimedToday => (LastClaimUtc + Offset).Date >= LocalToday;
    async Task LoadOffset()
    {
        try { Offset = TimeSpan.FromMinutes(await _js.InvokeAsync<int>("eval", "-new Date().getTimezoneOffset()")); } catch { }
    }
    public HashSet<int> CompletedFor(int skillId) => _done.TryGetValue(skillId, out var s) ? s : new();

    readonly IJSRuntime _js;
    public GameStateService(SupabaseFinanceService db, IJSRuntime js) { _db = db; _js = js; Resort(); }

    public async Task InitAsync()
    {
        await LoadOffset(); Tick();
        if (!_db.Active) { SeedBadges(); CheckStreak(); return; } // demo mode keeps the mock seed data
        LoadError = null; Loaded = false;
        try
        {
            var p = await _db.GetProfile() ?? throw new InvalidOperationException("profile not found");
            Username = p.Username; Avatar = p.AvatarUrl ?? "violet"; VirtualBalance = p.VirtualBalance; Xp = p.Xp; StreakDays = p.StreakDays;
            var needSave = p.SavingsTs is null || p.LoanTs is null || p.ClaimTs is null;
            LastClaimUtc = p.ClaimTs is { } ct ? FromU(ct) : DateTime.UtcNow.AddDays(-1);
            Savings = p.Savings; SavingsAt = p.SavingsTs is { } st ? FromU(st) : DateTime.UtcNow; LoanBalance = p.LoanBalance; LoanApr = p.LoanApr; LoanPayment = p.LoanPayment;
            LoanAt = p.LoanTs is { } lt ? FromU(lt) : DateTime.UtcNow; CreditScore = p.CreditScore < 300 ? 650 : p.CreditScore;
            _done.Clear(); QuizDone.Clear(); QuizPerfect.Clear(); ActivitiesDone.Clear(); Holdings.Clear(); _basis.Clear(); Activity.Clear(); Traded = false;
            LoadPortfolio(p.Portfolio);
            foreach (var l in await _db.GetProgress()) if (l.Completed)
            {
                if (l.MiniLessonIndex == -1) QuizDone.Add(l.SkillId);
                else if (l.MiniLessonIndex == -2) { QuizDone.Add(l.SkillId); QuizPerfect.Add(l.SkillId); }
                else { if (!_done.ContainsKey(l.SkillId)) _done[l.SkillId] = new(); _done[l.SkillId].Add(l.MiniLessonIndex); }
            }
            foreach (var r in await _db.GetQuizResults()) { QuizDone.Add(r.SkillId); if (r.Perfect) QuizPerfect.Add(r.SkillId); }
            Activity.AddRange((await _db.GetTransactions()).Select(t => new ActivityItem(t.Title, t.AmountDelta, t.Category)));
            if (Activity.Any(a => a.Category == "trade")) Traded = true;
            _others.Clear();
            _others.AddRange((await _db.GetLeaderboard()).Where(b => b.Id != _db.UserId).Select(b => new Player(b.Username, b.AvatarUrl ?? "", b.Level, b.NetWorth > 0 ? b.NetWorth : b.VirtualBalance)));
            Loaded = true; SeedBadges(); SettleBank();
            if (needSave) Enqueue(() => _db.SaveProfile(Snapshot()));   // upgrade older rows to the new time format right away
        }
        catch (Exception e) { Console.WriteLine(e.Message); LoadError = "We couldn't load your profile. Check your connection and try again."; }
        CheckStreak(); Resort(); OnChange?.Invoke();
    }

    public async Task RefreshBoard()
    {
        if (!Saving) return;
        try
        {
            _others.Clear();
            _others.AddRange((await _db.GetLeaderboard()).Where(b => b.Id != _db.UserId).Select(b => new Player(b.Username, b.AvatarUrl ?? "", b.Level, b.NetWorth > 0 ? b.NetWorth : b.VirtualBalance)));
            Resort(); OnChange?.Invoke();
        }
        catch { }
    }

    public async Task ResetProgress()
    {
        try
        {
            Traded = false;
            ActivitiesDone.Clear();
            if (_db.Active && Loaded) await _db.ResetAll();
            else { VirtualBalance = 12450; Xp = 9450; StreakDays = 5; Savings = 0; LoanBalance = 0; LoanApr = 0; LoanPayment = 0; CreditScore = 650; _done.Clear(); QuizDone.Clear(); QuizPerfect.Clear(); Holdings.Clear(); _basis.Clear(); Activity.Clear(); }
            await InitAsync(); Resort(); OnChange?.Invoke();
        }
        catch (Exception e) { Console.WriteLine(e.Message); SaveError = "Couldn't reset your progress."; OnChange?.Invoke(); }
    }

    public void DismissSaveError() { SaveError = null; OnChange?.Invoke(); }

    public void CompleteLesson(Skill s, int lesson, decimal delta, int xp)
    {
        if (!_done.ContainsKey(s.Id)) _done[s.Id] = new();
        _done[s.Id].Add(lesson);
        Apply(delta, xp, $"{s.Name}: lesson {lesson + 1}", s.Name);
        if (Saving) Enqueue(() => _db.SaveLesson(s.Id, lesson, delta));
    }

    public void ClaimDailyCash()
    {
        if (ClaimedToday) return;
        var reward = DailyRewards[StreakDays % 7];
        LastClaimUtc = DateTime.UtcNow; StreakDays++;
        Apply(reward, 50, StreakDays % 7 == 0 ? "Day 7 Treasure Chest!" : "Daily Cash", "daily");
    }

    void Apply(decimal delta, int xp, string title, string cat)
    {
        delta = Math.Max(delta, -VirtualBalance);   // you can't lose more than you have
        var before = Level; var pending = new List<string>();   // badge/level entries to save with this transaction
        VirtualBalance = Math.Max(0, VirtualBalance + delta); Xp += xp;
        Activity.Insert(0, new(title, delta, cat));
        if (Level > before) { var t = $"Level {Level} reached"; Activity.Insert(0, new(t, 0, "badge")); pending.Add(t); }
        var nowBadges = Badges.Where(b => b.Unlocked(this)).Select(b => b.Name).ToHashSet();
        var fresh = nowBadges.Except(_seen).FirstOrDefault(); _seen = nowBadges;
        if (Level > before) Celebrate = $"Level {Level} reached!";
        else if (fresh is not null) { Celebrate = $"Badge unlocked: {fresh}"; Activity.Insert(0, new($"Badge: {fresh}", 0, "badge")); pending.Add($"Badge: {fresh}"); }
        Resort(); OnChange?.Invoke();
        if (Saving) Enqueue(async () =>
        {
            await _db.LogTransaction(title, delta, cat);
            foreach (var b in pending) await _db.LogTransaction(b, 0, "badge");
            await _db.SaveProfile(Snapshot());
        });
    }

    void Resort() => Leaderboard = _others.Append(new Player(Username, Avatar, Level, NetWorth, true)).OrderByDescending(p => p.Balance).ToList();
    Task _chain = Task.CompletedTask;
    void Enqueue(Func<Task> a) => _chain = _chain.ContinueWith(_ => Safe(a), TaskScheduler.Default).Unwrap();   // saves run in order
    async Task Safe(Func<Task> a)
    {
        try { await a(); }
        catch (Exception e) { Console.WriteLine(e.Message); SessionExpired = e.Message.Contains("JWT") || e.Message.Contains("401"); SaveError = SessionExpired ? "Your session expired. Please log in again." : "Couldn't save your progress. Check your connection."; OnChange?.Invoke(); }
    }

    // Dates read back from Supabase can arrive as local time. Always convert to UTC before doing any math with them.
    static long U(DateTime d) => new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Utc)).ToUnixTimeSeconds();
    static DateTime FromU(long t) => DateTimeOffset.FromUnixTimeSeconds(t).UtcDateTime;
    static DateTime ToUtc(DateTime d) => d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : DateTime.SpecifyKind(d, DateTimeKind.Utc);

    // Bank & Loans
    public const int MonthSeconds = 60;                    // 1 real minute = 1 game month
    public const decimal SavingsApy = 0.045m;
    public decimal Savings { get; private set; }
    public DateTime SavingsAt { get; private set; } = DateTime.UtcNow;
    public decimal LoanBalance { get; private set; }
    public decimal LoanApr { get; private set; }
    public decimal LoanPayment { get; private set; }
    public DateTime LoanAt { get; private set; } = DateTime.UtcNow;
    public int CreditScore { get; private set; } = 650;
    public decimal SavingsNow => Savings * (decimal)Math.Pow(1 + (double)SavingsApy / 12, Math.Max(0, (DateTime.UtcNow - SavingsAt).TotalSeconds / MonthSeconds));
    public decimal MaxLoan => CreditScore >= 650 ? 10000 : CreditScore >= 550 ? 5000 : 1000;
    public static decimal AprFor(int score) => score >= 750 ? 0.06m : score >= 700 ? 0.09m : score >= 650 ? 0.14m : score >= 600 ? 0.20m : 0.28m;
    public static decimal PaymentFor(decimal p, decimal apr, int n) { var r = (double)apr / 12; return Math.Round((decimal)((double)p * r / (1 - Math.Pow(1 + r, -n))), 2); }
    public double SecondsToNextMonth => MonthSeconds - (DateTime.UtcNow - LoanAt).TotalSeconds % MonthSeconds;

    ProfileRow Snapshot(string? name = null, string? avatar = null) => new()
    {
        Id = _db.UserId, Username = name ?? Username, AvatarUrl = avatar ?? Avatar, VirtualBalance = VirtualBalance, Xp = Xp, Level = Level,
        StreakDays = StreakDays, LastLoginDate = LastClaimUtc, Portfolio = SavePortfolio(), Savings = Savings, SavingsAt = SavingsAt,
        LoanBalance = LoanBalance, LoanApr = LoanApr, LoanPayment = LoanPayment, LoanAt = LoanAt, CreditScore = CreditScore, NetWorth = NetWorth,
        SavingsTs = U(SavingsAt), LoanTs = U(LoanAt), ClaimTs = U(LastClaimUtc)
    };

    // Autopay: each game month the minimum payment is taken from your cash. Miss it and your credit score drops.
    public void SettleBank()
    {
        if (LoanBalance <= 0) return;
        var months = Math.Min(120, (int)((DateTime.UtcNow - LoanAt).TotalSeconds / MonthSeconds));
        if (months <= 0) return;
        decimal paid = 0; var late = 0;
        for (var i = 0; i < months && LoanBalance > 0; i++)
        {
            var owed = LoanBalance * (1 + LoanApr / 12); var pay = Math.Min(LoanPayment, owed);
            if (VirtualBalance - paid >= pay) { paid += pay; LoanBalance = owed - pay; CreditScore = Math.Min(850, CreditScore + 5); }
            else { LoanBalance = owed + 25; late++; CreditScore = Math.Max(300, CreditScore - 25); }
        }
        LoanAt = LoanAt.AddSeconds(months * MonthSeconds);
        if (LoanBalance < 0.01m) { LoanBalance = 0; LoanApr = 0; LoanPayment = 0; }
        Apply(-paid, 0, late > 0 ? $"Missed {late} loan payment(s). Credit score fell" : $"Loan autopay ({months} mo)", "bank");
    }
    public string? TakeLoan(decimal amount, int months)
    {
        if (LoanBalance > 0) return "Pay off your current loan first.";
        if (amount > MaxLoan) return $"With a score of {CreditScore}, you can borrow up to {MaxLoan:C0}.";
        LoanApr = AprFor(CreditScore); LoanBalance = amount; LoanPayment = PaymentFor(amount, LoanApr, months); LoanAt = DateTime.UtcNow;
        Apply(amount, 20, $"Loan taken: {amount:C0} at {LoanApr:P0} APR", "bank"); return null;
    }
    public string? PayLoan(decimal amount)
    {
        amount = Math.Min(amount, Math.Round(LoanBalance, 2));
        if (amount <= 0) return null;
        if (amount > VirtualBalance) return "Not enough cash for that payment.";
        LoanBalance -= amount;
        var cleared = LoanBalance < 0.01m;
        if (cleared) { LoanBalance = 0; LoanApr = 0; LoanPayment = 0; CreditScore = Math.Min(850, CreditScore + 20); }
        Apply(-amount, cleared ? 100 : 10, cleared ? "Loan paid off!" : "Loan payment", "bank"); return null;
    }
    public string? Deposit(decimal a)
    {
        if (a <= 0) return null; if (a > VirtualBalance) return "Not enough cash for that deposit.";
        Savings = SavingsNow + a; SavingsAt = DateTime.UtcNow; Apply(-a, 10, "Deposit to savings", "bank"); return null;
    }
    public string? WithdrawAll()
    {
        var s = SavingsNow; if (s <= 0) return null;
        var a = Math.Round(s, 2);   // pay out the whole balance; never reject because of fractions of a cent
        Savings = 0; SavingsAt = DateTime.UtcNow; Apply(a, 0, "Withdraw from savings", "bank"); return null;
    }
    public string? Withdraw(decimal a)
    {
        var s = SavingsNow; if (a <= 0) return null; if (a > s) return "That's more than your savings balance.";
        Savings = s - a; SavingsAt = DateTime.UtcNow; Apply(a, 0, "Withdraw from savings", "bank"); return null;
    }

    // Market Simulator
    static readonly Random Rng = new();
    public bool Bull { get; private set; } = true;
    public bool Traded { get; private set; }
    public List<Stock> Market { get; private set; } = new()
    {
        new("PIGG", "Piggy Bank ETF", "wallet", 100, 100, 0.8m), new("COIN", "GoldCoin Corp", "coins", 50, 50, 2.5m),
        new("RKTX", "Rocket Tech", "up", 25, 25, 5m), new("GRNE", "Green Energy", "leaf", 40, 40, 3m),
    };
    public Dictionary<string, int> Holdings { get; } = new();
    readonly Dictionary<string, decimal> _basis = new();
    public decimal Invested => Holdings.Sum(h => h.Value * Market.First(m => m.Symbol == h.Key).Price);
    public decimal NetWorth => VirtualBalance + Invested + SavingsNow - LoanBalance;

    static readonly Dictionary<string, decimal> BasePrice = new() { ["PIGG"] = 100, ["COIN"] = 50, ["RKTX"] = 25, ["GRNE"] = 40 };
    // Prices come from the clock, so everyone sees the same price at the same moment and a reload can't be abused.
    static decimal PriceAt(string sym, decimal basePrice, decimal vol, double s)
    {
        double ph = sym.Sum(c => c);
        var w = Math.Sin(s / 90.0) * 0.5 + Math.Sin(s / 23.0 + ph) * 0.3 + Math.Sin(s / 7.0 + ph * 2) * 0.15 + Math.Sin(s / 2.3 + ph * 3) * 0.05;
        return Math.Max(1m, Math.Round(basePrice * (1 + (decimal)w * vol / 12m), 2));
    }
    public void Tick()
    {
        var s = (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds; Bull = Math.Cos(s / 90.0) > 0;
        Market = Market.Select(m => m with { Prev = PriceAt(m.Symbol, BasePrice[m.Symbol], m.Vol, s - 1.5), Price = PriceAt(m.Symbol, BasePrice[m.Symbol], m.Vol, s) }).ToList();
    }

    public string? Buy(string sym, int qty)
    {
        var cost = Market.First(m => m.Symbol == sym).Price * qty;
        if (cost > VirtualBalance) return "Not enough cash for that trade pie";
        Holdings[sym] = Holdings.GetValueOrDefault(sym) + qty;
        _basis[sym] = _basis.GetValueOrDefault(sym) + cost; Traded = true;
        Apply(-cost, 10, $"Bought {qty} {sym}", "trade"); return null;
    }

    public string? Sell(string sym, int qty)
    {
        var own = Holdings.GetValueOrDefault(sym);
        if (qty > own || qty <= 0) return "You don't own that many shares ";
        var proceeds = Market.First(m => m.Symbol == sym).Price * qty;
        var cost = _basis[sym] * qty / own; _basis[sym] -= cost;
        if ((Holdings[sym] -= qty) == 0) { Holdings.Remove(sym); _basis.Remove(sym); }
        var pl = proceeds - cost; Traded = true;
        Apply(proceeds, pl > 0 ? 40 : 15, $"Sold {qty} {sym} ({(pl >= 0 ? "+" : "-")}{Math.Abs(pl):C0} P/L)", "trade"); return null;
    }
    public decimal AvgCost(string sym) => Holdings.TryGetValue(sym, out var n) && n > 0 ? _basis[sym] / n : 0;

    string SavePortfolio() => System.Text.Json.JsonSerializer.Serialize(Holdings.ToDictionary(h => h.Key, h => new[] { (decimal)h.Value, _basis.GetValueOrDefault(h.Key) }));
    void LoadPortfolio(string? json)
    {
        try
        {
            var data = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, decimal[]>>(json ?? "{}");
            if (data is null) return;
            foreach (var (k, v) in data)
            {
                var qty = v.Length > 0 ? (int)v[0] : 0;
                var basis = v.Length > 1 ? v[1] : 0m;
                if (qty > 0)
                {
                    Holdings[k] = qty;
                    _basis[k] = basis;
                    Traded = true;
                }
            }
        }
        catch { }
    }

    // Streak rules
    void CheckStreak()
    {
        if (StreakDays > 0 && (LastClaimUtc + Offset).Date < LocalToday.AddDays(-1))
        { StreakDays = 0; Activity.Insert(0, new("Streak lost. Start a new one today!", 0, "badge")); }
    }

    // Quizzes
    public HashSet<int> QuizDone { get; } = new();
    public HashSet<int> QuizPerfect { get; } = new();
    public void QuizAnswer(Skill s, decimal delta, int xp, string title) => Apply(delta, xp, title, s.Name);
    public void QuizAttempt(Skill s) { if (QuizDone.Add(s.Id) && Saving) Enqueue(() => _db.AddQuiz(s.Id)); }   // locks the quiz after the first answer
    public void QuizFinished(Skill s, bool perfect)
    {
        var first = QuizDone.Add(s.Id); var firstPerfect = perfect && QuizPerfect.Add(s.Id);
        OnChange?.Invoke();
        if (!Saving) return;
        if (first) Enqueue(() => _db.AddQuiz(s.Id));          // index -1 = quiz completed
        if (firstPerfect) Enqueue(() => _db.MarkPerfect(s.Id));   // index -2 = perfect quiz
    }
    public int NextStep(Skill s) { var c = CompletedFor(s.Id); for (var i = 0; i < s.Lessons; i++) if (!c.Contains(i)) return i; return s.Lessons; }

    // Activities
    public HashSet<int> ActivitiesDone { get; } = new();
    public bool AwardActivity(Skill s, decimal delta, int xp)
    {
        if (!ActivitiesDone.Add(s.Id)) return false;
        Apply(delta, xp, $"{s.Activity} complete", s.Name); return true;
    }

    // Badges
    public int LessonsDone => _done.Values.Sum(x => x.Count);
    public int SkillsMastered => Skills.Count(k => CompletedFor(k.Id).Count >= k.Lessons);
    public static readonly Badge[] Badges =
    {
        new("leaf", "First Steps", "Complete your first lesson", g => g.LessonsDone >= 1),
        new("book", "Quick Learner", "Complete 5 lessons", g => g.LessonsDone >= 5),
        new("award", "Skill Master", "Finish every lesson in one skill", g => g.SkillsMastered >= 1),
        new("award", "Financial Scholar", "Master all 6 skills", g => g.SkillsMastered >= 6),
        new("flame", "Streak Starter", "Reach a 3-day streak", g => g.StreakDays >= 3),
        new("up", "Week Warrior", "Reach a 7-day streak", g => g.StreakDays >= 7),
        new("up", "First Trade", "Make a trade in the Market", g => g.Traded),
        new("coins", "Five Figures", "Reach $25,000", g => g.VirtualBalance >= 25000),
        new("coins", "Six Figures", "Reach $100,000", g => g.NetWorth >= 100000),
        new("award", "Level 10", "Reach Level 10", g => g.Level >= 10),
        new("target", "Quiz Whiz", "Get a perfect score on a skill quiz", g => g.QuizPerfect.Count >= 1),
        new("target", "Brainiac", "Ace all 6 skill quizzes", g => g.QuizPerfect.Count >= 6),
        new("landmark", "Smart Saver", "Save $1,000 in your bank account", g => g.SavingsNow >= 1000),
        new("shield", "Credit Pro", "Reach a 750 credit score", g => g.CreditScore >= 750),
        new("crown", "Millionaire", "Hit $1,000,000", g => g.NetWorth >= 1_000_000),
    };

    public IReadOnlyList<Skill> Skills { get; } = new Skill[]
    {
        new(1, "Budgeting & Cash Flow", "pie", "bg-emerald-100", 3, "Monthly Paycheck Allocator", new[] {
            new Scenario("Your $2,000 paycheck just landed. What's your move?", new Choice[] {
                new("50/30/20: needs, wants, savings", 200, 150, "Smart! A simple rule keeps every dollar on a job."),
                new("Treat yourself to a shopping spree", -400, 40, "Fun now, but cash flow ran dry before month-end."),
                new("Stash it all, skip any fun money", 80, 90, "Safe, but no-fun budgets rarely last. Leave room to breathe.") }) }),
        new(2, "Banking & Savings", "landmark", "bg-sky-100", 3, "High-Yield vs. Hidden Fees", new[] {
            new Scenario("Two accounts: a 0.01% account with a $12 monthly fee, or a 4.5% high-yield with no fees.", new Choice[] {
                new("High-yield, no fees", 300, 140, "Compounding interest + zero fees = free money."),
                new("The one with the free toaster", -144, 40, "That toaster cost you $144 a year in fees."),
                new("Keep cash under the mattress", -60, 30, "Inflation quietly eats idle cash.") }) }),
        new(3, "Credit & Loans", "card", "bg-rose-100", 4, "APR Trap & Mortgage Simulator", new[] {
            new Scenario("Your car needs an $800 repair. How do you pay?", new Choice[] {
                new("Emergency Fund", -800, 160, "Exactly what it's for. No interest, no stress."),
                new("24% APR credit card", -1000, 50, "Minimum payments turn $800 into $1,000+."),
                new("Liquidate ETFs", -950, 70, "Sold at a bad time and triggered taxes. Ouch.") }) }),
        new(4, "Assets vs. Liabilities", "scale", "bg-violet-100", 3, "Build Your Balance Sheet", new[] {
            new Scenario("You have $1,000. What goes on your balance sheet?", new Choice[] {
                new("Index fund (asset)", 120, 150, "Assets put money in your pocket."),
                new("New phone on credit (liability)", -250, 40, "It loses value and costs interest."),
                new("Rental-property down payment", 300, 130, "Great, if cash flow covers the costs.") }) }),
        new(5, "Stock Market & ETFs", "bars", "bg-amber-100", 4, "Live Bull/Bear Market Trader", new[] {
            new Scenario("The market dropped 12% overnight. Your portfolio is red. You...", new Choice[] {
                new("Panic sell everything", -600, 40, "Locked in losses. Fear is expensive."),
                new("Hold your diversified ETFs", 250, 140, "Time in the market beats timing the market."),
                new("Buy the dip on a hot single stock", -300, 70, "Concentrated bets are gambling, not investing.") }) }),
        new(6, "Taxes & Wealth Protection", "shield", "bg-teal-100", 3, "Side-Hustle Tax Optimizer", new[] {
            new Scenario("You earned $2,000 from a side hustle. Tax time...", new Choice[] {
                new("Set aside 25% and track expenses", 350, 150, "Deductions found, no surprises."),
                new("Ignore it and hope for the best", -700, 30, "Back taxes plus penalties. Ouch."),
                new("Report it but skip deductions", 0, 80, "Legal, but you overpaid.") }) }),
    };
}