using Microsoft.JSInterop;
using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;
using Supabase;

using WealthQuest.Models;

namespace WealthQuest.Services;

public class SupabaseFinanceService
{
    readonly string _url, _key; Client? _client;

    public Guid UserId { get; private set; }
    public bool Configured => !string.IsNullOrWhiteSpace(_url) && !string.IsNullOrWhiteSpace(_key);
    public bool SignedIn => UserId != Guid.Empty;
    public bool Active => Configured && SignedIn;

    readonly Microsoft.JSInterop.IJSRuntime _js;
    public bool Ready { get; private set; }
    public SupabaseFinanceService(IConfiguration cfg, Microsoft.JSInterop.IJSRuntime js)
    {
        _js = js;
        _url = cfg["Supabase:Url"] ?? "";
        _key = cfg["Supabase:AnonKey"] ?? "";
    }

    async Task<Client> C() { if (_client is null) { _client = new Client(_url, _key); await _client.InitializeAsync(); } return _client; }

    // ---------- Login ----------
    public async Task<bool> SignIn(string email, string password)
    {
        var s = await (await C()).Auth.SignIn(email, password);
        if (s?.User?.Id is { } id) { UserId = Guid.Parse(id); await Persist(); return true; }
        return false;
    }

    public async Task<bool> SignUp(string email, string password, string username)
    {
        var s = await (await C()).Auth.SignUp(email, password,
            new Supabase.Gotrue.SignUpOptions { Data = new() { ["username"] = username } });
        if (s?.User?.Id is { } id) { try { await (await C()).Auth.SignOut(); } catch { } await Forget(); return true; }   // sign up, then the player logs in
        return false;
    }

    public async Task<List<QuizResultRow>> GetQuizResults()
    {
        try { return (await (await C()).From<QuizResultRow>().Where(x => x.UserId == UserId).Get()).Models; } catch { return new(); }
    }
    public async Task AddQuiz(int skillId) => await (await C()).From<QuizResultRow>().Insert(new QuizResultRow { UserId = UserId, SkillId = skillId, Perfect = false });
    public async Task MarkPerfect(int skillId) =>
        await (await C()).From<QuizResultRow>().Where(x => x.UserId == UserId && x.SkillId == skillId).Set(x => x.Perfect, true).Update();

    public async Task ResetAll()
    {
        var c = await C(); var name = (await GetProfile())?.Username ?? "Player";
        await c.From<LessonProgressRow>().Where(x => x.UserId == UserId).Delete();
        try { await c.From<QuizResultRow>().Where(x => x.UserId == UserId).Delete(); } catch { }
        await c.From<TransactionRow>().Where(x => x.UserId == UserId).Delete();
        await c.From<ProfileRow>().Upsert(new ProfileRow { Id = UserId, Username = name, VirtualBalance = 10000, NetWorth = 10000, CreditScore = 650, Xp = 0, Level = 1, StreakDays = 0, LastLoginDate = DateTime.UtcNow.AddDays(-2), Portfolio = "{}" });
    }

    // ---------- Forgot password ----------
    public string? Email => _client?.Auth.CurrentUser?.Email;
    public async Task DeleteAccount()
    {
        var c = await C(); await c.Rpc("delete_my_account", null);
        try { await c.Auth.SignOut(); } catch { }
        await Forget(); UserId = Guid.Empty;
    }

    public async Task SendReset(string email) => await (await C()).Auth.ResetPasswordForEmail(email);
    public async Task<bool> BeginRecovery(string accessToken, string refreshToken) => (await (await C()).Auth.SetSession(accessToken, refreshToken))?.User is not null;
    public async Task SetPassword(string password)
    {
        var c = await C();
        await c.Auth.Update(new Supabase.Gotrue.UserAttributes { Password = password });
        try { await c.Auth.SignOut(); } catch { }
        await Forget(); UserId = Guid.Empty;
    }

    public static string Friendly(Exception e)
    {
        var m = e.Message ?? "";
        if (m.Contains("invalid_credentials")) return "Wrong email or password.";
        if (m.Contains("user_already_exists") || m.Contains("already registered")) return "That email is already registered. Try logging in.";
        if (m.Contains("weak_password")) return "That password is too weak. Use 6 or more characters.";
        if (m.Contains("rate_limit") || m.Contains("429")) return "Too many tries. Please wait a minute and try again.";
        if (m.Contains("email_not_confirmed")) return "Please confirm your email first.";
        if (m.Contains("Database error")) return "Couldn't create the account. That username or email may already be taken.";
        if (m.Contains("email_address_invalid") || m.Contains("validation_failed")) return "Please enter a valid email address.";
        if (e is HttpRequestException || m.Contains("Failed to fetch") || m.Contains("NetworkError")) return "Can't reach the server. Check your internet.";
        return "Something went wrong. Please try again.";
    }

    async Task Persist()
    {
        var ses = _client?.Auth.CurrentSession; if (ses?.AccessToken is null) return;
        await _js.InvokeVoidAsync("localStorage.setItem", "wq_at", ses.AccessToken);
        await _js.InvokeVoidAsync("localStorage.setItem", "wq_rt", ses.RefreshToken ?? "");
    }
    async Task Forget() { await _js.InvokeVoidAsync("localStorage.removeItem", "wq_at"); await _js.InvokeVoidAsync("localStorage.removeItem", "wq_rt"); }

    public async Task RestoreSession()
    {
        try
        {
            if (Configured && !SignedIn)
            {
                var at = await _js.InvokeAsync<string?>("localStorage.getItem", "wq_at");
                var rt = await _js.InvokeAsync<string?>("localStorage.getItem", "wq_rt");
                if (!string.IsNullOrEmpty(at) && !string.IsNullOrEmpty(rt))
                {
                    var ses = await (await C()).Auth.SetSession(at, rt);
                    if (ses?.User?.Id is { } id) { UserId = Guid.Parse(id); await Persist(); }
                }
            }
        }
        catch { try { await Forget(); } catch { } }
        Ready = true;
    }

    public async Task SignOut() { try { await (await C()).Auth.SignOut(); await Forget(); } catch { } UserId = Guid.Empty; }

    // ---------- Data (same as before) ----------
    public async Task<ProfileRow?> GetProfile() => (await (await C()).From<ProfileRow>().Where(p => p.Id == UserId).Get()).Models.FirstOrDefault();

    public async Task<List<ProfileRow>> GetLeaderboard() =>
        (await (await C()).From<ProfileRow>().Order("net_worth", Postgrest.Constants.Ordering.Descending).Limit(100).Get()).Models;

    public async Task<List<LessonProgressRow>> GetProgress() =>
        (await (await C()).From<LessonProgressRow>().Where(p => p.UserId == UserId).Get()).Models;

    public async Task<List<TransactionRow>> GetTransactions() =>
        (await (await C()).From<TransactionRow>().Where(t => t.UserId == UserId).Order("created_at", Postgrest.Constants.Ordering.Descending).Limit(15).Get()).Models;

    public async Task SaveProfile(ProfileRow p) => await (await C()).From<ProfileRow>().Upsert(p);

    public async Task SaveLesson(int skillId, int index, decimal net) =>
        await (await C()).From<LessonProgressRow>().Insert(new LessonProgressRow { UserId = UserId, SkillId = skillId, MiniLessonIndex = index, Completed = true, NetProfitLoss = net });

    public async Task LogTransaction(string title, decimal delta, string cat) =>
        await (await C()).From<TransactionRow>().Insert(new TransactionRow { UserId = UserId, Title = title, AmountDelta = delta, Category = cat });
}