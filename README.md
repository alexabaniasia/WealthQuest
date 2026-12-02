# WealthQuest: Get Rich!

A gamified financial literacy web app. Players learn six core money skills, test themselves with real-world quizzes using virtual money, and compete on a leaderboard to reach the goal: **$1,000,000**.

**Made by:** [Your name / team] | **Course:** [Course name] | **Date:** [Date]

## Features

- **6 main skills, 20 mini-lessons:** Budgeting, Banking & Savings, Credit & Loans, Assets vs. Liabilities, Stock Market & ETFs, Taxes & Wealth Protection
- **Skill quizzes:** 5 items per quiz, with 4 knowledge questions (wager virtual money, with combo multipliers) and 1 real-world scenario where your decision changes your wallet
- **Virtual money:** gain and lose cash based on your decisions, with XP and levels
- **Daily streak:** log in on consecutive days to claim bigger rewards ($100 up to a $500 chest on day 7)
- **Rich List:** live ranking by net worth (cash + savings + investments - loans)
- **Market Simulator:** four stocks with moving prices and a bull/bear market
- **Bank & Loans:** a savings account (4.5% APY), loans with rates based on your credit score, and automatic monthly payments (1 minute = 1 month in the game)
- **Badges, profile, and reset:** unlock badges, change your username and avatar, and reset your progress

## Tech Stack

- Blazor WebAssembly (.NET 8)
- Tailwind CSS (via CDN)
- Supabase (authentication and Postgres database)

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download) or newer
- A free [Supabase](https://supabase.com) account
- An internet connection (Tailwind and fonts load from a CDN)

## Setup

### 1. Create the database
1. Create a new project on Supabase.
2. Open **SQL Editor** and run the whole contents of `schema.sql`. This creates the tables, security rules, and signup trigger.
3. Go to **Authentication → Sign In / Providers → Email** and turn **Confirm email** off.

### 2. Add your keys
Open `wwwroot/appsettings.json` and fill in your values from **Project Settings → API**:

```json
{ "Supabase": { "Url": "https://YOUR-PROJECT.supabase.co", "AnonKey": "YOUR-ANON-KEY" } }
```

Use only the **anon** (public) key. Never put the `service_role` key in this app.

### 3. Run the app
```
dotnet restore
dotnet run
```
Open the address that `dotnet run` prints, for example `http://localhost:5000`.

**Demo mode:** leave `Url` and `AnonKey` empty to run with sample data and no login.

### Optional: password reset
In Supabase, go to **Authentication → URL Configuration** and set **Site URL** to your app's address.

## Project Structure

```
Layout/       Main layout (sidebar, header, right panel)
Pages/        Dashboard, Learning Map, Market, Bank, Leaderboard, Badges, Profile
Components/   Lesson flow, quiz, skill cards, login, shared pop-up shell
Services/     GameStateService (game rules and state), SupabaseFinanceService (database),
              LearnBank / QuizMore / ContentBank (lessons, questions, scenarios)
wwwroot/      index.html and appsettings.json
schema.sql    Database setup script
```

## How It Meets the Requirements

| Requirement | Where in the app |
|---|---|
| Main lessons with mini lessons (at least 6 skills) | Dashboard and Learning Map: 6 skills, 20 mini-lessons |
| Quiz or activity that mimics the real world | Wager quizzes with a real-world scenario, Market Simulator, Bank & Loans |
| Virtual money that rises and falls with decisions | Wallet changes after every answer, trade, deposit, and loan |
| Streak that gives money for consecutive logins | Daily Streak widget and the Claim Daily Cash button |
| Ranking by money | Rich List (net worth) on the sidebar panel and the Leaderboard page |
| Goal: Get Rich | Net worth meter toward $1,000,000 |

## Known Limitations

- Game rules run in the browser, so a technical user could edit their own balance. A public version would move the rules to the server.
- Designed for desktop screens (about 1200px wide or more).
- Tailwind loads from a CDN, so it needs an internet connection.