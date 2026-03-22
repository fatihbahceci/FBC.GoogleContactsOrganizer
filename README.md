# FBC.GoogleContactsOrganizer

> **The contact manager Google should have built.**
> 17+ smart filters, 8 bulk operations, Find & Replace, phone number cleanup, type standardization, prefix injection, contact splitting — all the tools contacts.google.com is missing.

---

**Why?** Google Contacts has no way to bulk-change phone types, clean dirty numbers, split multi-number contacts, or filter by phone digit count. This tool does all of that and more — locally or on a server.

**How?** A lightweight .NET web app that talks to the Google People API. Your data stays in Google — we just give you the power tools.

---

## Highlights

| Feature | What it does |
|---------|-------------|
| **Find & Replace** | Search and replace across any field (name, phone, email, notes...) with case/whole-field options |
| **Split Contacts** | One contact with 3 phones becomes 3 contacts, each with 1 phone — labels, emails, addresses copied automatically |
| **Phone Cleanup** | Detect and remove dashes, dots, parens from phone numbers — or just spaces — your choice |
| **Phone Type Fix** | Change `CellularVoice` / `Mobil` / `Cep Telefonu` to standard `mobile` in bulk |
| **Phone Prefix** | Add `+90` or `0` to numbers that don't have it, or force-add any prefix |
| **Smart Filters** | Filter by digit count, prefix, suffix, phone type, label, duplicate names, missing fields... |
| **Offline Cache** | Contacts cached in SQLite — app loads instantly, Google API only called on explicit Refresh |
| **Real-time Progress** | SSE-based live progress: `23 / 75 — Ahmet KAYA` during all bulk operations |

---

## All Features

### Filters (17+)

**Phone & Email**
- Multiple Phone Numbers — contacts with 2+ phones
- No Phone Number
- Dirty Phone Numbers — numbers containing `-`, `(`, `.` or other non-standard characters
- By Phone Type — dropdown showing all detected types with counts (e.g., `CellularVoice (75)`, `mobile (231)`)
- Starts With / Ends With — find numbers starting with `05`, `+90` or ending with `00`
- Digit Count — filter by exact digit count (10, 11, 12, 13, 14, or custom)
- Multiple Emails
- No Email

**Labels & Names**
- No Labels — contacts not in any group
- By Label(s) — multi-select label filter
- Duplicate Names — contacts sharing the same display name
- Incomplete Name — missing first or last name
- No Organization

**Other**
- Has/No Address
- Has/No Birthday
- Has Notes

### Bulk Operations (8)

| Operation | Description |
|-----------|-------------|
| **Manage Labels** | Batch add or remove labels from selected contacts. Includes "Create New Label" inline |
| **Split Contacts** | Separate multi-phone contacts. Options: copy fields, keep labels, add extra label, `(n)` suffix on last name |
| **Find & Replace** | Search/replace in firstName, lastName, phone, email, org, jobTitle, notes, nickname. Case-sensitive and whole-field options |
| **Clean Phone Numbers** | Scan for non-standard characters, choose which to remove (dash, dot, parens, spaces...) |
| **Change Phone Type** | Convert one type to another (e.g., `CellularVoice` to `mobile`). Custom type input supported |
| **Add Phone Prefix** | Prepend `+90`, `0`, or any text. "Only if missing" or "Always" mode |
| **Delete Contacts** | Remove selected contacts |
| **Export** | CSV or fixed-length text with selectable fields, headers, and padding |

All bulk operations include:
- Retry with backoff (3 attempts on 429/502/503)
- 200ms delay between API calls to avoid rate limiting
- Real-time SSE progress: `x / total — Contact Name`

### Contact Editing (Right Panel)

Click any contact to open the edit panel with all fields:

- First Name, Last Name, Nickname
- Phone Numbers (multiple, with type: mobile/home/work/main/other)
- Email Addresses (multiple, with type)
- Addresses (multiple, full breakdown: street, city, region, zip, country)
- Organization, Job Title
- Birthday (YYYY-MM-DD)
- URLs (multiple, with type: homepage/work/blog/profile)
- Relations (multiple: spouse, child, parent, sibling, friend...)
- Notes (free text)
- Labels (checkbox list + inline "Create New Label")

After saving, only the edited contact is refreshed from Google (not the entire list).

### Label Management

- Create, delete labels from dedicated "Labels" panel
- Bulk add/remove labels via modal with tabs
- Inline label creation in edit panel and bulk modals
- Duplicate label handling (reuses existing if name conflict)
- Label member count display

### Export

- **CSV** — proper quoting, selectable fields
- **Fixed-Length Text** — columnar format with configurable padding
- Scope: all contacts or filtered list only
- Include/exclude header row
- Exports from local cache (no Google API call)

### Authentication

Two OAuth2 modes:

| Mode | Use Case | Setup |
|------|----------|-------|
| **Desktop** | Local use, no server needed | Create "Desktop app" credentials. Browser opens for login, loopback handles callback |
| **Web** | Server deployment | Create "Web application" credentials. Configure redirect URI |

Connected Google account email displayed in navbar and disconnect button.

### Caching & Performance

- Contacts cached in SQLite as JSON on first fetch
- App startup loads from cache (instant, no API call)
- "Fetch from Google" button for manual refresh
- Single-contact refresh after edit (not full reload)
- View preferences (columns, language, export fields) persisted in SQLite

### Internationalization

- English + Turkish with runtime switching
- i18n system with JSON language files
- Easy to add new languages (add `lang/{code}.json`)

---

## Quick Start

```bash
cd FBC.GoogleContactsOrganizer
dotnet run
# Open http://localhost:5062
```

## Google API Setup

1. Create a project at [Google Cloud Console](https://console.cloud.google.com)
2. Enable the [People API](https://console.cloud.google.com/apis/library/people.googleapis.com)
3. Configure OAuth consent screen with scope `https://www.googleapis.com/auth/contacts`
4. Create OAuth credentials:
   - **Desktop**: Choose "Desktop app" type
   - **Web**: Choose "Web application", add redirect URI `http://localhost:5062/api/auth/callback`
5. Enter Client ID and Client Secret in the Settings page

The in-app Help page has step-by-step instructions with direct links to Google Cloud Console.

## Configuration

`appsettings.json`:
```json
{
  "Database": {
    "Path": "./Database/FBC.GoogleContactsOrganizer.db"
  }
}
```

Paths can be relative (resolved from executable directory) or absolute.

## Publishing

```bash
dotnet publish -p:PublishProfile=win-x64-framework-dependent
dotnet publish -p:PublishProfile=win-x64-self-contained
dotnet publish -p:PublishProfile=linux-x64-framework-dependent
dotnet publish -p:PublishProfile=linux-x64-self-contained
```

## Windows Service

```batch
cd scripts
install-windows-service.bat
```

## Linux Service (systemd)

```bash
cd scripts
sudo bash install-linux-service.sh
```

## Tech Stack

- .NET 10 Minimal API + FBC.Mediator
- SQLite + EF Core + FBC.DBRepository
- Alpine.js 3.x + Bootstrap 5.3 + Tabulator 6.x
- Google People API v1
- Server-Sent Events for real-time progress
