# Messaging & Notifications

FoundrLink provides near-real-time collaborative communication through AJAX-polled threaded direct messaging (`Messages.aspx`), live header unread badges (`User.Master`), and an actionable notification center (`Notifications.aspx`).

---

## 1. Direct Messaging System (`Messages.aspx`)

The `Messages.aspx` interface offers a two-pane chat workspace powered by ASP.NET AJAX `<asp:ScriptManager>`, conditional `<asp:UpdatePanel>` regions (`upThreads`, `upMessages`, `upChatPoll`), and `<asp:Timer ID="tmrChatPoll" Interval="3000" />`:

```mermaid
flowchart LR
    subgraph LeftPane ["Left Sidebar: upThreads (UpdatePanel)"]
        SearchUser["txtSearchThreads (AutoPostBack search)"]
        ThreadList["Thread Cards:<br/>• Partner Avatar (ResolveAvatarUrl)<br/>• Partner Name & Last Message<br/>• Timestamp & Unread Dot"]
    end

    subgraph RightPane ["Right Panel: upMessages (UpdatePanel)"]
        Header["Recipient Profile Header + View Profile link"]
        MessageHistory["Message Scroll Container (#msgScrollArea):<br/>• Received Bubbles (Left)<br/>• Sent Bubbles (Right)<br/>• HtmlEncode + Checkmark"]
        InputArea["txtMessageInput + btnSend (vgSendMessage)"]
    end

    Timer["upChatPoll: tmrChatPoll (3s)"] -->|Checks MAX(MessageId)| CheckNew{"latestMessageId > LastSeenMessageId?"}
    CheckNew -- "Yes" --> Refresh["LoadThreads + LoadMessages + ScrollChatToBottom"]
    InputArea -->|PRG Postback| InsertDB["Insert dbo.Messages + Update dbo.Conversations.LastMessageAt"]
```

### Key Implementation Details (`Messages.aspx` & `Messages.aspx.cs`):
1. **Real-Time 3-Second Polling (`tmrChatPoll_Tick`):**
   - Stores `LastSeenMessageId` in `ViewState` on initial `!IsPostBack` load.
   - Every 3,000 ms, `tmrChatPoll_Tick` queries `SELECT ISNULL(MAX(MessageId), 0) FROM dbo.Messages WHERE ReceiverId = @UserId OR SenderId = @UserId`.
   - Only when a newer `MessageId` exists does it rebind `upThreads` and `upMessages` and inject a startup script scrolling `#msgScrollArea` to the bottom—avoiding unnecessary DOM flicker.
2. **Thread Search & Unread Tracking:**
   - Searching threads filters by partner `FullName` or `Company` via `txtSearchThreads_TextChanged` and updates `upThreads`.
   - Opening a thread marks unread messages (`ReceiverId = @UserId AND IsRead = 0`) as read (`IsRead = 1`).
3. **Auto-Expanding Multiline Composer, Validation, XSS Encoding & PRG:**
   - `txtMessageInput` uses `TextMode="MultiLine"` (`Rows="1"`) with auto-resize up to `120px`; pressing `Enter` submits the message via `btnSend`, while `Shift + Enter` inserts a newline.
   - `ValidationGroup="vgSendMessage"` pairs `RequiredFieldValidator` with `CustomValidator` (`cvMessageInput_ServerValidate`), enforcing active non-self partner verification, `ValidationService.SanitizeText`, and a 2,000-character limit.
   - Rendered message text is HTML-encoded (`Server.HtmlEncode(...)`) with newline `<br/>` formatting, while partner names and headers use `Mode="Encode"` and `<%#: ... %>`.
   - `btnSend_Click` persists the message and executes a PRG redirect (`~/Messages.aspx?partnerId=...`) so browser refreshes never duplicate sent messages.

---

## 2. Actionable Notification Center (`Notifications.aspx`)

The `Notifications.aspx` hub organizes incoming alerts, collaboration/connection invitations, and platform updates:

### Categorized Filter Tabs:
- **All Notifications:** Complete chronological stream.
- **Requests:** Connection and collaboration requests requiring user action (`Accept` / `Decline`).
- **Matches:** System-generated co-founder/startup match alerts.
- **Activity:** Alerts on startup updates, profile views, and activity.
- **System:** Administrative announcements and moderation/verification updates.

### Interactive Actions & State Handling:
- Supports `LinkButton` command actions (`MarkRead`, `Accept`, `Decline`, `MarkAllRead`) with state validation so already-processed requests cannot be re-executed.
- `User.Master.cs` refreshes the global unread notification and unread message badges during `Page_PreRender`, ensuring counts reflect actions taken during the current postback immediately.

---

> [!TIP]
> Wondering how administrators govern the platform? Proceed to **[Admin Console & Moderation](Admin-Console-and-Moderation)**.
