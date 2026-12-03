# Project Overview & Vision

## 1. Executive Summary
**FoundrLink** is a centralized, enterprise-grade digital platform engineered to bridge the critical matchmaking gap between early-stage technical builders, business co-founders, and angel/venture capital investors. While early-stage startup ideation is abundant, research consistently reveals that over 65% of high-potential ventures collapse prior to institutional financing due to co-founder misalignment and inefficient capital discovery.

FoundrLink addresses this friction through a vetted matchmaking engine (`MatchmakingEngine`), structured startup profiles, direct threaded messaging with AJAX polling, role-based workflows, SMTP password recovery, and administrative moderation. Built on **Microsoft .NET Framework 4.7.2** and **ASP.NET Web Forms**, the system emphasizes clean layered design across presentation Web Forms, application services, object-oriented domain models, and native connected/disconnected ADO.NET data access.

---

## 2. Problem Statement & Research Evidence

### The Real-World Problem
- **Current Situation:** Early-stage entrepreneurs rely on fragmented, generic professional social networks (e.g., LinkedIn) or noisy community forums (Reddit, Discord, WhatsApp groups) to find technical co-founders and pitch investors.
- **Specific Problem:** Existing channels lack a structured taxonomy for startup stages (Idea/Concept, Pre-Seed, Seed Stage, Series A), skill matrix matching, real-time capital commitments, and automated moderation to filter spam and speculative claims.
- **Who Experiences It:**
  1. *Technical Builders:* Engineers and architects possessing technical execution capabilities but lacking commercial, fundraising, or go-to-market (GTM) expertise.
  2. *Business Founders:* Domain experts with market insights seeking high-caliber system architects to build a viable minimum viable product (MVP).
  3. *Angel Investors & VCs:* Capital allocators overwhelmed with unvetted, unstructured pitch submissions lacking standard metrics (MRR, funding goal, team size).
- **Academic & Empirical Evidence:** Extensive research by Harvard Business School professor Noam Wasserman (*The Founder's Dilemmas*) demonstrates that **65% of early-stage venture collapses stem from co-founder team disharmony** and mismatched technical/business commitment.
- **Consequences of Leaving It Unresolved:** Prolonged search cycles, suboptimal founder partnerships, wasted seed capital, and delayed commercialization of viable innovations.

---

## 3. Target User Personas & Stakeholder Analysis

```mermaid
mindmap
  root((FoundrLink Ecosystem))
    Founders
      Create & Manage Startup Listings
      Monitor Portfolio in MyStartups
      Define Open Positions & Roles
      Post Milestone Updates
      Review Collaboration Requests
    Co-Founders & Builders
      Discover Startups by Stage & Sector
      Filter by Required Tech Stack
      Highlight "I Can Offer" & "Looking For"
      Apply & Connect Directly
    Investors & Angels
      Browse Curated Deal Flow
      Inspect Traction & MRR Metrics
      Request Decks & Introductions
      Filter by Stage & Industry
    Platform Administrators
      Monitor Platform KPIs & Charts
      Audit & Manage User Accounts
      Moderate & Approve Startup Listings
      Resolve Violation Tickets with Notes
```

| Stakeholder Persona | Key Needs | Pain Points | Primary System Usage |
|---|---|---|---|
| **Founders** | Visibility for startup, finding complementary technical/operational talent, discovering active seed investors. | High noise-to-signal ratio on generic social platforms; cold outreach often ignored. | Manage venture portfolio (`MyStartups.aspx`), create/edit startup listings (`ManageStartup.aspx`), publish team needs, handle `CollaborationRequests.aspx`. |
| **Co-Founders / Builders** | Finding vetted early-stage startups with genuine traction, equity transparency, and compatible culture. | Unclear commitment expectations; difficulty assessing founder credibility. | Browse startups by industry and required skills (`ExploreStartups.aspx`); inspect teams (`TeamDetails.aspx`); showcase skill matrices (`Profile.aspx`). |
| **Investors** | Curated deal flow, verified founder credentials, stage-appropriate check sizes, and clear traction metrics. | Overwhelmed inbox with spam; lack of standardized metrics in informal pitches. | Filter startups by sector/stage; evaluate problem-solution statements (`StartupDetails.aspx`); request pitch decks and message founders. |
| **Platform Admins** | Quality assurance, user verification, compliance monitoring, and platform growth metrics. | Fraudulent pitch submissions; abusive direct outreach; duplicate accounts. | Supervise user registrations (`Admin/ManageUsers.aspx`), review startup submissions (`Admin/ManageStartups.aspx`), resolve reports (`Admin/Reports.aspx`), monitor KPIs (`Admin/Dashboard.aspx`). |

---

## 4. Competitive Analysis & Value Proposition

| Platform | Strengths | Critical Limitations | FoundrLink Value Proposition |
|---|---|---|---|
| **LinkedIn** | Massive professional user base; broad career history. | Generic networking; lack of startup funding metrics, stage filtering, or co-founder skill alignment algorithms. | Purpose-built startup profile schemas with Funding Raised/Goal and MRR tracking. |
| **Wellfound (formerly AngelList Talent)** | Tech job listings and candidate matching. | Heavy pivot toward established mid-market tech hiring rather than formative co-founder equity matchmaking. | High-touch matchmaking cards with explicit "Commitment" (Full-time / Equity) and "I Can Offer / Looking For" dimensions. |
| **Y Combinator Co-Founder Matching** | Exclusive co-founder candidate directory. | Walled garden restricted primarily to YC applicant cohorts; lacks integrated investor deck request workflow. | Open, structured application process with multi-faceted filtering (Industry, Stage, Skill, Team Size). |

---

## 5. System Scope

### ✅ In-Scope Features
1. **Curated Public Discovery & Authentication:**
   - Landing page (`Default.aspx`) with platform statistics, "Actively Raising" showcase cards, and public legal/support routes (`Support.aspx`, `PrivacyPolicy.aspx`, `Terms.aspx`).
   - Self-service registration (`Register.aspx`), login (`Login.aspx`) with cache-backed throttling and session rotation, and SMTP-based tokenized password recovery (`ForgotPassword.aspx`, `ResetPassword.aspx`).
2. **Member Collaboration Workspace:**
   - Interactive user dashboard (`Dashboard.aspx`) with connection growth metrics and deadline tracking.
   - Founder venture portfolio (`MyStartups.aspx`) and full startup lifecycle editor (`ManageStartup.aspx`) with open positions, milestone updates, and FK-safe transactional deletion.
   - Multi-faceted startup directory (`ExploreStartups.aspx`), startup detail view (`StartupDetails.aspx`), and team breakdown (`TeamDetails.aspx`).
   - Co-founder discovery directory (`FindCoFounders.aspx`) with skill tags, availability filters, and polymorphic `BaseUser` role profiles (`Profile.aspx`) plus account/security preferences (`Settings.aspx`).
   - Unified collaboration & connection request hub (`CollaborationRequests.aspx`) with Received/Sent tabs and status filters (`All`, `Pending`, `Accepted`, `Declined`, `Withdrawn`).
   - Direct 1-on-1 threaded messaging (`Messages.aspx`) featuring 3-second ASP.NET AJAX `UpdatePanel` polling and read-status tracking, paired with an actionable notification center (`Notifications.aspx`) and live header badge refreshes (`User.Master`).
3. **Enterprise Administration Console (`/Admin/`):**
   - Real-time operational dashboard (`Admin/Dashboard.aspx`) with live KPI cards and database-backed charts.
   - User lifecycle management (`Admin/ManageUsers.aspx`) for role assignment, verification badges, and Active/Pending/Suspended toggles.
   - Startup moderation queue (`Admin/ManageStartups.aspx`) for approving, rejecting, and featuring listings.
   - Ticketed report moderation (`Admin/Reports.aspx`) with priority triage, `ResolutionNotes` audit history, and `DisconnectedReportsRepository` analytics.
4. **Developer Tooling & Automated Verification:**
   - Compiled console regression harness (`run-tests.ps1` executing 27 tests in `Tests/TestRunner.cs`).
   - Local Wi-Fi/LAN mobile testing reverse proxy (`run-mobile.cmd` + `mobile-proxy.js`).

### ❌ Out-of-Scope (Deliberate Design Boundaries)
- **Live Escrow Payment Settlement:** Financial transactions are represented via recorded funding goals and commitments rather than direct third-party payment gateways (Razorpay/Stripe).
- **Third-Party OAuth Providers:** Focused on self-contained enterprise credential security using 60,000-iteration PBKDF2-HMAC-SHA256 hashing and tokenized SMTP recovery.
- **Dedicated WebSocket Brokers (SignalR):** Near-real-time chat updates are delivered cleanly through ASP.NET AJAX `<asp:ScriptManager>`, conditional `<asp:UpdatePanel>` regions, and `<asp:Timer>` polling in `Messages.aspx`.

---

> [!NOTE]
> Proceed to **[System Architecture & Tech Stack](System-Architecture-and-Tech-Stack)** to understand how these requirements translate into our 4-tier architecture.
