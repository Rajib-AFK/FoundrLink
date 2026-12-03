# Team Work Distribution

**Course:** CE545 — Enterprise Computing Through .NET Frameworks  
**Academic Year:** 2026–27  
**Team Size:** Exactly 3 Students  
**Repository:** [Rajib-AFK/FoundrLink](https://github.com/Rajib-AFK/FoundrLink)

---

## 1. Team Roster & Module Responsibilities

| Member | Student ID | Primary Technical Specialization | Secondary Responsibilities |
|---|---|---|---|
| **Yash Vinchhi** | `24SOECE11091` | **Lead Software Architect & Backend/Database Specialist**<br/>21-table SQL Server schema & migrations (`FoundrLinkDB`), ADO.NET repositories (`DataAccess/`), `Core/` domain models, `MyStartups` & `CollaborationRequests` workflows, Terraform & Azure infrastructure. | System architecture documentation, mobile LAN testing proxy (`mobile-proxy.js`), wiki & DevOps automation. |
| **Rajibul Sheikh** | `24SOECE11114` | **Frontend Lead / ASP.NET Web Forms Designer**<br/>3 Master Pages (`Site.Master`, `User.Master`, `Admin.Master`), 24 ASPX Web Forms, local Bootstrap/Icons CSS design system, server-side `ValidationGroup` controls, SMTP password recovery (`EmailService`), AJAX-polled `Messages.aspx`. | UI/wireframe documentation, local SVG assets (`Images/`), `TSEE_COMPLIANCE.md`, `README.md`. |
| **Chirag Fofandi** | `24SOECE11138` | **QA & Security Lead / Admin & Moderation Specialist**<br/>Admin portal (`Admin/`), OWASP ASVS security hardening (`SecurityHelper.cs`, PBKDF2-SHA256 60,000 iterations, `ViewStateUserKey`, XSS encoding, IDOR fixes), 27-test automated suite (`Tests/TestRunner.cs`), compliance audit. | Viva preparation, Git version control audit, moderation ticket workflow (`ResolutionNotes`). |

---

## 2. Deliverable Ownership by Rubric Phase

### Phase 1: TCIE-I — Exploration & UI Wireframes (20 Marks)
| Deliverable / Task | Owner | Reviewer | Source Evidence Path | Status |
|---|---|---|---|---|
| Problem exploration & research citations | Yash Vinchhi | Chirag Fofandi | `docs/01-project-definition.md` | ✅ VERIFIED |
| Software Requirements Specification (SRS) | Rajibul Sheikh | Yash Vinchhi | `docs/03-requirements.md` | ✅ VERIFIED |
| Screen inventory & wireframe mapping | Rajibul Sheikh | Chirag Fofandi | `docs/04-wireframes-and-ui.md` | ✅ VERIFIED |
| TCIE-I Voice-Viva preparation notes | Chirag Fofandi | Team | `docs/10-viva-preparation.md` | ✅ VERIFIED |

---

### Phase 2: TCIE-II — Layouts & Database Design (20 Marks)
| Deliverable / Task | Owner | Reviewer | Source Evidence Path | Status |
|---|---|---|---|---|
| System architecture & multi-tier diagram | Yash Vinchhi | Rajibul Sheikh | `docs/05-system-architecture.md` | ✅ VERIFIED |
| Normalized ER Diagram & 3NF review | Yash Vinchhi | Chirag Fofandi | `docs/06-database-design.md` | ✅ VERIFIED |
| SQL schema & seed data creation (21 tables) | Yash Vinchhi | Rajibul Sheikh | `Database/FoundrLink_Schema_And_Seed.sql`, `01`–`03` | ✅ VERIFIED |
| Master page layout architecture | Rajibul Sheikh | Yash Vinchhi | `Site.Master`, `User.Master`, `Admin.Master` | ✅ VERIFIED |
| TCIE-II Voice-Viva preparation notes | Chirag Fofandi | Team | `docs/10-viva-preparation.md` | ✅ VERIFIED |

---

### Phase 3: TSEE — Full Implementation (50 Marks)
| Deliverable / Task | Owner | Reviewer | Source Evidence Path | Status |
|---|---|---|---|---|
| Web Forms UI implementation (24 ASPX pages) | Rajibul Sheikh | Yash Vinchhi | Root `.aspx` & `Admin/*.aspx` | ✅ IMPLEMENTED |
| Server-side ASP.NET Validation & SMTP Recovery | Rajibul Sheikh | Chirag Fofandi | `Services/EmailService.cs`, `ForgotPassword.aspx`, `ResetPassword.aspx` | ✅ IMPLEMENTED |
| Real-time AJAX Polling Chat (`Messages.aspx`) | Rajibul Sheikh | Yash Vinchhi | `Messages.aspx`, `Messages.aspx.cs` | ✅ IMPLEMENTED |
| ADO.NET DAL & Disconnected Reports | Yash Vinchhi | Chirag Fofandi | `Helpers/DbHelper.cs`, `DataAccess/` | ✅ IMPLEMENTED |
| OOP Domain Models & Matchmaking | Yash Vinchhi | Rajibul Sheikh | `Core/Models/`, `Core/Services/` | ✅ IMPLEMENTED |
| Portfolio & Collaboration Workflows | Yash Vinchhi | Rajibul Sheikh | `MyStartups.aspx`, `CollaborationRequests.aspx` | ✅ IMPLEMENTED |
| PBKDF2-SHA256, Session Rotation & OWASP ASVS | Chirag Fofandi | Yash Vinchhi | `Helpers/SecurityHelper.cs`, `Web.config`, `Web.Release.config` | ✅ IMPLEMENTED |
| Admin Console & Moderation (`ResolutionNotes`) | Chirag Fofandi | Rajibul Sheikh | `Admin/`, `Services/ModerationService.cs` | ✅ IMPLEMENTED |
| Automated Regression Suite (27 Tests / 8 Suites) | Chirag Fofandi | Yash Vinchhi | `Tests/TestRunner.cs`, `run-tests.ps1` | ✅ VERIFIED |
| Azure Deployment, Hardening & Terraform IaC | Yash Vinchhi | Chirag Fofandi | `terraform/`, `server.md`, Azure Wiki pages | ✅ VERIFIED |
| TSEE Compliance & Synchronized Wiki | Team | Team | `TSEE_COMPLIANCE.md`, `wiki/`, GitHub & Gitea Wikis | ✅ PUBLISHED |

---

## 3. Mentor Progress Review Log

- **Initial Review (October 2026):** Database schema validated on LocalDB; ADO.NET data access abstractions verified; SRS, architectural diagrams, and ERD documentation signed off.
- **Mid-Term Review (November 2026):** Core screens integrated with `DataAccess/` and `Core/` OOP models; Terraform IaC and Azure App Service / SQL security hardening completed.
- **Final TSEE Evaluation (December 2026):** OWASP ASVS security audit completed (60,000-iteration PBKDF2-SHA256, session rotation, DB revalidation, XSS/CSRF/IDOR fixes), SMTP password recovery, `MyStartups.aspx`, AJAX-polled `Messages.aspx`, 27 automated tests passing (`.\run-tests.ps1`), and `TSEE_COMPLIANCE.md` + wiki documentation finalized.
