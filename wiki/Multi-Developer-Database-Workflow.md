# Multi-Developer Database Workflow

When multiple engineers work simultaneously on FoundrLink, having a standardized database workflow prevents connection conflicts, schema drift, and accidental production overwrites.

---

## 1. Collaboration Topologies: Local vs. Shared Cloud

```mermaid
flowchart TD
    subgraph ModeA ["Topology A: Independent Local Databases (Offline / Feature Isolation)"]
        DevA1["Yash (LocalDB)"] --> DBLocal1[("(localdb)\MSSQLLocalDB")]
        DevA2["Rajibul (LocalDB)"] --> DBLocal2[("(localdb)\MSSQLLocalDB")]
        DevA3["Chirag (LocalDB)"] --> DBLocal3[("(localdb)\MSSQLLocalDB")]
    end

    subgraph ModeB ["Topology B: Centralized Shared Cloud Database (Recommended for Integration)"]
        DevB1["Yash (Visual Studio)"] -->|Encrypted TLS / Port 1433| CloudDB[("Azure SQL Database<br/>FoundrLinkDB")]
        DevB2["Rajibul (Visual Studio)"] -->|Encrypted TLS / Port 1433| CloudDB
        DevB3["Chirag (Visual Studio)"] -->|Encrypted TLS / Port 1433| CloudDB
        ProductionVM["Azure App Service / IIS"] -->|Encrypted TLS / Port 1433| CloudDB
    end
```

| Dimension | Topology A: LocalDB | Topology B: Shared Azure SQL |
|---|---|---|
| **Internet Dependency** | Works 100% offline | Requires stable internet connection |
| **Team Synchronization** | Requires running ordered SQL scripts locally | Live data instant sync across all teammates |
| **Testing State** | Local test records only | Real end-to-end messaging & notifications testable between machines |
| **Cloud Cost** | ₹0 / Completely Free | ~$5/month (Basic 5 DTU Tier) |

---

## 2. Managing Firewall Rules for Remote Developers

When using Azure SQL Database, the firewall blocks incoming connections by default:

1. Navigate to your Azure SQL Server in the Azure Portal.
2. Under **Security -> Networking**, enable **"Allow Azure services and resources to access this server"**.
3. Add client IP firewall rules for active team members and click **Save**.

---

## 3. Safe Connection String Management (No Leaked Secrets)

To allow developers to switch between LocalDB and Cloud SQL without committing credentials to Git:

Modify `Web.config` locally using an ignored external config file or Azure App Service settings:
```xml
<connectionStrings configSource="connectionStrings.user.config">
</connectionStrings>
```
Create `connectionStrings.user.config` locally (ignored via `.gitignore`):
```xml
<connectionStrings>
  <add name="FoundrLinkDb"
       connectionString="Server=tcp:<server>.database.windows.net,1433;Initial Catalog=FoundrLinkDB;Persist Security Info=False;User ID=<admin>;Password=<strong-password>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

---

## 4. Schema Migration & Collaboration Etiquette

1. **Never drop existing columns without communication:** Add new columns with `NULL` or safe defaults.
2. **Ordered Idempotent Migration Scripts:** FoundrLink tracks incremental changes in `Database/` with numbered prefixes targeting `USE [FoundrLinkDB];`:
   - `Database/FoundrLink_Schema_And_Seed.sql` (base 20 tables + `@ripaldesign.studio` seed data)
   - `Database/01_PasswordResetTokens.sql` (`dbo.PasswordResetTokens`)
   - `Database/02_CollaborationConcurrencyIndexes.sql` (filtered pending-request unique indexes)
   - `Database/03_ModerationResolutionNotes.sql` (`ResolutionNotes` on `dbo.ModerationReports`)
3. **Use Idempotent SQL Checks:** Guard every `CREATE TABLE`, `CREATE INDEX`, and `ALTER TABLE` with `OBJECT_ID(...) IS NULL`, `sys.indexes`, or `INFORMATION_SCHEMA.COLUMNS` checks so scripts can be re-run safely.

---

> [!TIP]
> Preparing for academic viva evaluation? Proceed to **[Academic Rubric & Viva Guide](Academic-Rubric-and-Viva-Guide)**.
