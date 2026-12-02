# WealthQuest: Get Rich!

A gamified financial literacy web app. Learn money skills, test them with quizzes and real-world decisions, and grow your virtual wealth toward $1,000,000.

## Features
- **6 core skills:** Budgeting, Banking & Savings, Credit & Loans, Assets vs. Liabilities, Stocks & ETFs, Taxes & Wealth Protection. Each has mini-lessons.
- **Quizzes with real stakes:** wager virtual money on each question, build combos, and face a real-world scenario as the boss question.
- **Virtual money:** your decisions win or lose cash, XP, and levels.
- **Market Simulator:** buy and sell stocks in a live bull/bear market.
- **Bank & Loans:** earn interest on savings, borrow with a rate based on your credit score, and build or damage that score.
- **Daily streak:** claim bonus cash for logging in on consecutive days.
- **Leaderboard:** players ranked by net worth (cash + savings + investments - loans).
- **Badges, profiles, and progress saving** to your account.

## Tech Stack
- Blazor WebAssembly (.NET 8)
- Tailwind CSS
- Supabase (authentication and database)

## Getting Started
1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Create a project at [supabase.com](https://supabase.com), then run `schema.sql` in the SQL Editor.
3. In Supabase, go to **Authentication → Sign In / Providers → Email** and turn **Confirm email** off.
4. Copy your project URL and **anon** key (Project Settings → API Keys) into `wwwroot/appsettings.json`:
   ```json
   { "Supabase": { "Url": "https://YOUR-PROJECT.supabase.co", "AnonKey": "YOUR-ANON-KEY" } }
   ```
5. Run the app:
   ```
   dotnet run
   ```

Leave the keys empty to try the game in demo mode with sample data.

## Notes
Game rules run in the browser, so it isn't cheat-proof.
