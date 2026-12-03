# Welcome to the FoundrLink Wiki

[![Platform](https://img.shields.io/badge/Platform-.NET%20Framework%204.7.2-512BD4?logo=dotnet)](System-Architecture-and-Tech-Stack)
[![Application Type](https://img.shields.io/badge/Architecture-ASP.NET%20Web%20Forms%20%2B%20Services-blue)](System-Architecture-and-Tech-Stack)
[![Database](https://img.shields.io/badge/Database-SQL%20Server%20LocalDB-CC292B?logo=microsoftsqlserver)](Database-Design-and-Data-Dictionary)
[![Deployment](https://img.shields.io/badge/Deployment-Azure%20App%20Service%20%26%20IIS-0078D4?logo=microsoftazure)](Deployment-to-Azure-Windows-Server)
[![IaC](https://img.shields.io/badge/IaC-Terraform-7B42BC?logo=terraform)](Infrastructure-as-Code-Terraform)
[![Academic Course](https://img.shields.io/badge/Course-CE545%20Enterprise%20Computing-green)](Academic-Rubric-and-Viva-Guide)
[![Wiki Status](https://img.shields.io/badge/Wiki-Updated%20v2.0-brightgreen)](#)

Welcome to the official, end-to-end technical documentation and knowledge base for **FoundrLink** — an enterprise-grade digital platform engineered to bridge the critical matchmaking gap between early-stage technical builders, business co-founders, and angel/venture capital investors.

This wiki provides comprehensive documentation covering the 4-tier architecture, 21-table SQL Server schema, OWASP ASVS security hardening, ASP.NET Web Forms server-side validation, core user and administrative workflows, automated regression testing (`run-tests.ps1`), cloud deployment on Azure, and CE545 TSEE academic compliance.

---

## 🎯 Executive Summary & Mission

While early-stage startup ideation is abundant globally, research demonstrates that **over 65% of high-potential ventures collapse prior to institutional financing due to co-founder disharmony, mismatched technical/business commitment, and fragmented capital discovery**.

FoundrLink addresses this friction through a unified, vetted matchmaking platform offering:
- **Multi-Dimensional Compatibility Matching:** Pairing technical builders (CTOs, system architects) with business operators (CEOs, GTM leaders) via `MatchmakingEngine` and structured `FounderProfiles` skill matrices.
- **Structured Startup Showcase & Deal Flow:** Providing angel investors and venture capitalists with standardized startup metrics, funding goals, traction indicators, open roles, and founder venture management (`MyStartups.aspx`, `ManageStartup.aspx`).
- **Real-Time Collaboration & Requests:** Threaded 1-on-1 messaging (`Messages.aspx`) with 3-second ASP.NET AJAX `UpdatePanel` polling, unified collaboration/connection request tracking (`CollaborationRequests.aspx`), and actionable notifications (`Notifications.aspx`).
- **Enterprise Governance & Moderation:** A dedicated `/Admin/` Console with live DB-backed dashboard charts, user lifecycle management, startup approval queues, and ticketed violation reporting with audit `ResolutionNotes`.

```mermaid
flowchart LR
    A["💡 Technical Founders<br/>(System Architects)"] <-->|Co-Founder Matchmaking| B["💼 Business Founders<br/>(GTM / CEOs)"]
    A <-->|AJAX-Polled Messaging| C["💰 Angel Investors & VCs<br/>(Deal Flow)"]
    B <-->|Pitch Decks & Metrics| C
    A & B & C -->|Moderation & Audit| D["🛡️ Platform Administration<br/>(Vetting & Moderation)"]
```

---

## 📚 Wiki Table of Contents

Navigate the complete documentation using the organized categories below:

### 1. 📌 Platform Overview & Core Concepts
* **[Project Overview & Vision](Project-Overview-and-Vision)**: Problem statement, market failure analysis, target user personas, competitive comparison (vs. LinkedIn, Wellfound, YC Matching), and current system scope.

### 2. 🏛️ Architecture & Database Design
* **[System Architecture & Tech Stack](System-Architecture-and-Tech-Stack)**: 4-tier architectural blueprint (24 ASPX Web Forms & 3 Master Pages -> Application Services & `SecurityHelper` -> `Core/` OOP Domain Models & `DataAccess/` ADO.NET Repositories -> `FoundrLinkDB`), page lifecycle, and Architecture Decision Records (ADRs).
* **[Database Design & Data Dictionary](Database-Design-and-Data-Dictionary)**: Complete 21-table relational database schema across `FoundrLink_Schema_And_Seed.sql` and migrations `01`–`03`, ER diagram, 3NF normalization, concurrency indexes, and pre-seeded `@ripaldesign.studio` accounts.

### 3. 🚀 Developer Onboarding & Setup
* **[Getting Started & Local Setup](Getting-Started-and-Local-Setup)**: Prerequisites, Visual Studio 2022/2026 setup, ordered execution of the schema and migrations `01`–`03` on LocalDB (`FoundrLinkDB`), running the 27-test suite (`.\run-tests.ps1`), and mobile LAN proxy testing (`.\run-mobile.cmd`).
* **[Configuration & Connection Strings](Configuration-and-Connection-Strings)**: Deep dive into `Web.config`, `Web.Release.config` transformations, SMTP `appSettings`, 20 MB upload limits, HTTP security headers, and secret hygiene.

### 4. 💻 Core Workflows & User Guides
* **[Authentication & Role Workflows](Authentication-and-Role-Workflows)**: Registration, role assignments (`Founder`, `Investor`, `Co-Founder`, `Admin`), PBKDF2-SHA256 login with throttling, session ID rotation, and SMTP tokenized password recovery (`ForgotPassword.aspx` / `ResetPassword.aspx`).
* **[Startup Management & Discovery](Startup-Management-and-Discovery)**: Creating and editing ventures (`ManageStartup.aspx`), founder venture portfolio (`MyStartups.aspx`), multi-faceted discovery (`ExploreStartups.aspx`, `StartupDetails.aspx`), team details (`TeamDetails.aspx`), and unified collaboration requests (`CollaborationRequests.aspx`).
* **[Co-Founder Matchmaking & Profiles](Co-Founder-Matchmaking-and-Profiles)**: Co-founder search directory (`FindCoFounders.aspx`), skill alignment ("I Can Offer" vs. "Looking For"), polymorphic `BaseUser` role badges (`Profile.aspx`), and connection invitations.
* **[Messaging & Notifications](Messaging-and-Notifications)**: Threaded 1-on-1 direct messaging (`Messages.aspx`) with `UpdatePanel`/`Timer` polling, PRG submission, XSS encoding, global `PreRender` unread badges (`User.Master`), and actionable notification center (`Notifications.aspx`).

### 5. 🛡️ Administration, Security & Governance
* **[Admin Console & Moderation](Admin-Console-and-Moderation)**: Administrator dashboard (`Admin/Dashboard.aspx`) with DB-backed charts, user account management (`Admin/ManageUsers.aspx`), startup review pipeline (`Admin/ManageStartups.aspx`), and ticket resolution (`Admin/Reports.aspx` with `ResolutionNotes` and `DisconnectedReportsRepository`).
* **[Security & State Management](Security-and-State-Management)**: OWASP ASVS hardening — 60,000-iteration PBKDF2-HMAC-SHA256 with automatic legacy hash migration, request-scoped DB session revalidation, `ViewStateUserKey` CSRF binding, cache-backed login throttling, URL log redaction, magic-byte image validation, and multi-tier state management.

### 6. ☁️ DevOps & Cloud Hosting
* **[Deployment to Azure Windows Server](Deployment-to-Azure-Windows-Server)**: Azure VM provisioning, Windows Server 2022 with IIS 10.0, Azure SQL PaaS, Web Deploy, automated SSL/TLS certificates with Let's Encrypt (`win-acme`), and cost optimization.
* **[Infrastructure as Code — Terraform](Infrastructure-as-Code-Terraform)**: Full Terraform configuration for automated Azure provisioning — App Service (`terraform/appservice/`), VM (`terraform/`), IIS bootstrap, Azure SQL, VNet, NSG, firewall rules, and outputs reference.
* **[Multi-Developer Database Workflow](Multi-Developer-Database-Workflow)**: Connecting remote team members simultaneously to a shared cloud database, IP firewall whitelisting, and idempotent schema migration etiquette.
* **[Azure Infrastructure & Cost Report](Azure-Infrastructure-and-Cost-Report)**: Resource inventory and monthly Azure App Service + SQL cost breakdown.
* **[Azure Security Hardening](Azure-Security-Hardening)**: Applied Azure App Service and SQL Server security hardening controls.

### 7. 🎓 Academic Rubric & Viva Preparation
* **[Academic Rubric & Viva Guide](Academic-Rubric-and-Viva-Guide)**: Alignment with CE545 TCIE-I, TCIE-II, and TSEE criteria (`TSEE_COMPLIANCE.md`), true OOP (`BaseEntity` / `BaseUser` polymorphism), connected vs. disconnected ADO.NET, .NET collections, 27 automated unit tests, and viva Q&A.
* **[Team Work Distribution](Team-Work-Distribution)**: Roster, individual responsibilities, deliverable ownership across TCIE-I/TCIE-II/TSEE, and progress records.

### 8. ❓ Reference & Support
* **[Troubleshooting & FAQ](Troubleshooting-and-FAQ)**: Diagnosing and resolving LocalDB / `FoundrLinkDB` errors, IIS Express port conflicts, 20 MB upload limits, and GitHub/Gitea wiki deployment steps.

---

## 👥 Engineering Team & Academic Attribution

FoundrLink was developed for **CE545 — Enterprise Computing Through .NET Frameworks (Academic Year 2026–27)**.

| Team Member | Student ID | Primary Technical Specialization |
|---|---|---|
| **Yash Vinchhi** | `24SOECE11091` | **Lead Software Architect & Backend/Database Specialist**<br/>Database schema & migrations, ADO.NET repositories, connection pooling, domain modeling, Terraform & Azure infrastructure. |
| **Rajibul Sheikh** | `24SOECE11114` | **Frontend Lead & ASP.NET Web Forms Designer**<br/>Master pages (`Site.Master`, `User.Master`, `Admin.Master`), local Bootstrap/CSS design system, 24 ASPX Web Forms, server-side validation, AJAX polling UI. |
| **Chirag Fofandi** | `24SOECE11138` | **QA & Security Lead / Admin & Moderation Specialist**<br/>Administration portal, OWASP ASVS security hardening, PBKDF2-SHA256 & session state architecture, 27-test harness (`Tests/TestRunner.cs`), TSEE compliance audit. |

- **Faculty Mentor:** Prof. CE545 Project Coordinator
- **Repository:** [Rajib-AFK/FoundrLink](https://github.com/Rajib-AFK/FoundrLink)
- **Live Wiki:** [https://github.com/Rajib-AFK/FoundrLink/wiki](https://github.com/Rajib-AFK/FoundrLink/wiki)

---

> [!TIP]
> Use the persistent **Sidebar** on the right side of this wiki to quickly jump between topics at any time!
