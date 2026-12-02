# FoundrLink User Credentials (Development & Testing)

All seeded demo, admin, founder, and test accounts strictly use the `@ripaldesign.studio` domain (see [GEMINI.md](GEMINI.md)) and share the default development password **`Password123`** unless changed via registration, profile settings, or password reset.

> **Security Notice:** These credentials are strictly for local development, TSEE evaluation, and automated testing. Never reuse development passwords in production environments.

---

## 1. Primary Test Accounts (Default Login Roles)

These four accounts are defined in [GEMINI.md](GEMINI.md), [Database/FoundrLink_Schema_And_Seed.sql](Database/FoundrLink_Schema_And_Seed.sql), and the offline fallback store ([Helpers/LocalFallbackStore.cs](Helpers/LocalFallbackStore.cs)):

| Role | Email | Password | Intended Portal |
|---|---|---|---|
| **Platform Admin** | `admin@ripaldesign.studio` | `Password123` | Admin Console (`/Admin/Dashboard.aspx`) |
| **Startup Founder** | `founder@ripaldesign.studio` | `Password123` | User Dashboard (`/Dashboard.aspx`) |
| **Technical Co-Founder** | `cofounder@ripaldesign.studio` | `Password123` | User Dashboard (`/Dashboard.aspx`) |
| **Angel Investor** | `investor@ripaldesign.studio` | `Password123` | User Dashboard (`/Dashboard.aspx`) |

> **Local DB Note:** In the current local `(localdb)\MSSQLLocalDB` (`FoundrLinkDb`) instance, `investor@ripaldesign.studio` (`UserId = 21`) currently has `Status = Inactive` (can be toggled back to `Active` in `/Admin/ManageUsers.aspx`).

---

## 2. Extended Seed Accounts (`FoundrLink_Schema_And_Seed.sql`)

Defined in the seed script with default password `Password123`:

| Name | Role | Email | Password |
|---|---|---|---|
| Yash Vinchhi | Founder | `yash@ripaldesign.studio` | `Password123` |
| Rachit Agrawal | Co-Founder | `rachit@ripaldesign.studio` | `Password123` |
| Chirag K F | Founder | `chirag@ripaldesign.studio` | `Password123` |
| Ananya Iyer | Marketing | `ananya@ripaldesign.studio` | `Password123` |
| Manoj Tiwari | Co-Founder | `manoj@ripaldesign.studio` | `Password123` |
| Shreya Joshi | Co-Founder | `shreya@ripaldesign.studio` | `Password123` |

---

## 3. Additional Accounts in Current Local Database (`FoundrLinkDb`)

Active accounts observed in the local `(localdb)\MSSQLLocalDB` `dbo.Users` table (unless their passwords were manually changed):

| UserId | Full Name | Role | Email | Status |
|---|---|---|---|---|
| 1 | Yash Vinchhi | Founder | `yash.vinchhi@ripaldesign.studio` | Active |
| 2 | Rachit Dudhaiya | Co-Founder | `rachit.patel@ripaldesign.studio` | Active |
| 3 | Chirag Fofandi | Founder | `darshchen@ripaldesign.studio` | Active |
| 4 | Ananya Iyer | Investor | `ananya.iyer@ripaldesign.studio` | Active |
| 5 | Arjun Sharma | Co-Founder | `arjun.sharma@ripaldesign.studio` | Active |
| 6 | Priya Malhotra | Co-Founder | `priya.m@ripaldesign.studio` | Active |
| 7 | Vikram Singh | Co-Founder | `vikram.ux@ripaldesign.studio` | Active |
| 8 | Sarah Khan | Founder | `sarah.khan@ripaldesign.studio` | Active |
| 9 | Manoj Tanna | Investor | `m.tanna@ripaldesign.studio` | Active |
| 10 | Sumit Kumar | Founder | `dev@ripaldesign.studio` | Active |
| 11 | Princess Rathore | Founder | `princess@ripaldesign.studio` | Active |
| 12 | Monica Rajput | Investor | `mrajput@ripaldesign.studio` | Active |
| 13 | Alia Bhatt | Founder | `alia@ripaldesign.studio` | Active |
| 14 | Admin User | Admin | `admin.platform@ripaldesign.studio` | Active |
| 15 | Jatin Das | Investor | `jadas@ripaldesign.studio` | Active |
| 17 | Yash Bichi | Founder | `yash@ripaldesign.studio` | Active |
| 18 | Admin User | Admin | `admin@ripaldesign.studio` | Active |
| 19 | Demo Founder | Founder | `founder@ripaldesign.studio` | Active |
| 20 | Yash Vinchi | Investor | `cofounder@ripaldesign.studio` | Active |
| 21 | Demo Investor | Investor | `investor@ripaldesign.studio` | Inactive |
