# HNTAS Digital Web (`HNTAS.DIGITAL.WEB`)

## Overview
The HNTAS Digital Service is a unified platform designed to manage, submit, and validate heat network data in line with regulatory requirements.

---

## ⚙️ Technology Stack

| Layer | Technology |
| :--- | :--- |
| **Runtime** | .NET 10, C# |
| **Web Framework** | ASP.NET Core MVC |
| **UI Rendering** | Razor Pages / Razor Views |


### 🧱 High-level Architecture


```mermaid
graph LR
    WEB["HNTAS.DIGITAL.WEB<br/>MVC Frontend"]
    CORE["HNTAS.DIGITAL.CORE<br/>Web API"]
    DB["AWS DocumentDB<br/>MongoDB-compatible"]

    WEB --> CORE --> DB
```

## Purpose
The service supports:
- Compliance with heat network regulations.
- Submission and validation of KPI data.
- Monitoring and assurance of heat network performance.



## Running Locally

### Prerequisites
- .NET 10 SDK
- Backend API running


## Getting Started

Clone the repository and restore dependencies from the root directory:


```bash
git clone <repository-url>
cd hntas-digital-web/HNTAS
dotnet restore
```

### Run Web App
```bash
cd HNTAS.Web.UI
dotnet run --launch-profile https
```

### Public policy assistant

The assistant is disabled by default. Set `PolicyAssistant:Enabled` to `true` in
appsettings (or set the environment variable `PolicyAssistant__Enabled=true`) to enable it.
When the flag is `false` or unset, the navigation link is hidden and both GET and POST
requests to the assistant return 404 without calling the AI service.

When enabled, the **Policy assistant** link beside **Document library** opens `/policy-assistant/index`.
The page and question submissions are available without signing in. The GOV.UK-style
form accepts up to 600 characters and displays AI-generated answers and their references.
Questions are independent; no conversation history is sent.

Set `PolicyAssistant__BaseUrl` (or `PolicyAssistant:BaseUrl` in configuration) to the
environment's deployed `hntas-ai-services` base URL. The web server calls
`POST <base URL>/v1/answers` with `{"question":"..."}`; no browser CORS configuration
or AWS credentials in this application are needed. Allow network access from the web
application to that service and use HTTPS outside local development.

The default URL is unset: questions display **The agent is offline** until configured.
Network failures, invalid responses and timeouts also display an unavailable message;
rate-limited requests ask the user to try again later. There are no sample-answer fallbacks.
The AI service's existing request limits still apply. Before public deployment, configure
appropriate abuse controls, monitoring and cost alerts for the AI service.
Only published, publicly accessible policy documents should be indexed. Users are warned
not to submit personal, case-specific or commercially sensitive information.

---

## Application URL
- Example: `https://localhost:7239`

---


