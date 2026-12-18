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

Set `PolicyAssistant:Enabled` in appsettings (or the environment variable
`PolicyAssistant__Enabled`) to control the assistant. The checked-in appsettings enables it.
When the flag is `false` or unset, the navigation link is hidden and both GET and POST
requests to the assistant return 404 without calling the AI service.

When enabled, the **Policy assistant** link beside **Document library** opens `/policy-assistant/index`.
The page and question submissions are available without signing in. The GOV.UK-style
form accepts up to 600 characters and displays AI-generated answers and their references.
It also displays the service's messages for clarification, requests outside its capability,
blocked requests, greetings and questions without a supported answer. Older service versions
that return a null `not_found` answer are supported during deployment.
Questions are independent; no conversation history is sent.

Set the `POLICY_ASSISTANT_BASE_URL` environment variable to the deployed
`hntas-ai-services` base URL. The web server calls `POST <base URL>/v1/answers`;
allow network access to the service and use HTTPS outside local development.
If the URL is unset or invalid, questions display **The agent is offline**.
Network failures, invalid responses and timeouts also display an unavailable message;
rate-limited requests ask the user to try again later. There are no sample-answer fallbacks.
The AI service's existing request limits still apply. Users are warned
not to submit personal, case-specific or commercially sensitive information.

---

## Application URL
- Example: `https://localhost:7239`

---


