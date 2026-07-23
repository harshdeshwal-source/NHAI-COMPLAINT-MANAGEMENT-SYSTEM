# NHAI-COMPLAINT-MANAGEMENT-SYSTEM

A role-based web application built during my summer internship at the **National Highways Authority of India (NHAI)**, IT Wing, for citizens to raise complaints about National Highways and for NHAI staff to track them through to resolution.

> Built with **ASP.NET Core MVC**, **HTML/CSS/JavaScript (jQuery)**, and **Microsoft SQL Server**.

---

## 📌 Overview

Highway-related issues — potholes, damaged signage, broken toll infrastructure, safety hazards, encroachments — are usually reported through scattered channels (email, phone helplines, generic grievance portals) with little visibility into who's responsible for fixing them or how long it's taking.

**NHCMS** replaces that with a single portal that gives every stakeholder in the complaint lifecycle their own dedicated view:

- **Citizens** raise a complaint and track it end-to-end.
- **Admins** triage incoming complaints and assign them to the right Field Officer.
- **Field Officers** work their assigned queue and mark complaints resolved.

Every status change is written to an append-only history table, so the full timeline of a complaint — not just its current state — is always auditable.

---

## ✨ Features

| Role | Capabilities |
|---|---|
| **Citizen** | Register/login, submit a complaint (category, description, location), view real-time status and full history of all complaints raised |
| **Admin** | View all complaints across the system, filter by status/category, assign a complaint to a Field Officer |
| **Field Officer** | View only complaints assigned to them, update status, mark complaints resolved with remarks |

Additional highlights:
- 🔐 Role-based authorization (`[Authorize(Roles = "...")]`) — a citizen can't reach admin/officer routes even by guessing the URL.
- ⚡ AJAX-driven UI (jQuery) — status updates and list refreshes happen without full page reloads.
- 🧾 Full audit trail via a dedicated `ComplaintStatusHistory` table — nothing is overwritten, only appended.
- 🎨 Custom design system per portal (distinct navy/saffron/green/indigo accents for Citizen, Admin, and Field Officer views).

---

## 🏗️ Tech Stack

| Layer | Technology |
|---|---|
| Frontend | HTML5, CSS3, JavaScript, jQuery, Bootstrap |
| Backend | ASP.NET Core MVC (C#) |
| Data Access | Entity Framework Core / ADO.NET |
| Database | Microsoft SQL Server (MSSQL) |
| Auth | ASP.NET Core Identity (cookie-based, role claims) |
| IDE | Visual Studio 2022 |

---

## 🧱 Architecture

Classic 3-tier MVC architecture:

```
Browser (Razor Views + jQuery/AJAX)
        │
        ▼
ASP.NET Core MVC Controllers (routing, validation, role-based auth)
        │
        ▼
Data Access Layer (EF Core / ADO.NET, parameterized queries)
        │
        ▼
Microsoft SQL Server
```

---

## 🗃️ Database Schema (simplified)

**Users** — `UserId, FullName, Email, PasswordHash, Role, Phone, CreatedAt`

**Complaints** — `ComplaintId, UserId (FK), Category, Description, Location, Status, AssignedOfficerId (FK), CreatedAt, UpdatedAt`

**ComplaintStatusHistory** — `HistoryId, ComplaintId (FK), ChangedByUserId (FK), OldStatus, NewStatus, Remarks, ChangedAt`

Complaint status flow: `Raised → Assigned → In Progress → Resolved`

---

## 📸 Screenshots
Citizen portal
<img width="1897" height="995" alt="report 4" src="https://github.com/user-attachments/assets/8e96a785-8093-4416-8987-568680882769" />

Admin Portal
<img width="1897" height="997" alt="report 1" src="https://github.com/user-attachments/assets/da16b3c3-2286-4b61-bb09-8cc1d96ac75f" />

Officer Portal
<img width="1917" height="992" alt="report 2" src="https://github.com/user-attachments/assets/16d8373d-a8b0-40f1-9d1b-d4b951e1c8ff" />


## 🚀 Getting Started

### Prerequisites
- [.NET SDK](https://dotnet.microsoft.com/download) (8.0+)
- SQL Server / SQL Server Express + SSMS
- Visual Studio 2022 (or VS Code with the C# extension)

### Setup

```bash
# Clone the repo
git clone https://github.com/<your-username>/HCGMS.git
cd HCGMS

# Restore dependencies
dotnet restore
```

1. Open `appsettings.json` and update the `ConnectionStrings:DefaultConnection` value to point to your SQL Server instance.
2. Run the database migrations / execute the provided schema script (`/Database/schema.sql`) in SSMS.
3. Build and run:

```bash
dotnet build
dotnet run
```

4. Navigate to `https://localhost:5001` (or the port shown in the console).

---

## 📂 Project Structure

```
HCGMS/
├── Controllers/
│   ├── AccountController.cs
│   ├── CitizenController.cs
│   ├── AdminController.cs
│   └── OfficerController.cs
├── Models/
│   ├── User.cs
│   ├── Complaint.cs
│   └── ComplaintStatusHistory.cs
├── Views/
│   ├── Citizen/
│   ├── Admin/
│   └── Officer/
├── wwwroot/
│   ├── css/
│   └── js/
├── Database/
│   └── schema.sql
└── Program.cs
```

---

## 🔮 Future Scope

- Integration with the central [CPGRAMS](https://pgportal.gov.in/) grievance portal
- SMS/email notifications on every status change
- Map-based complaint pinning using GPS/highway chainage
- Admin analytics dashboard — average resolution time by region/PIU
- Companion mobile app for Field Officers

---

## 🙏 Acknowledgement

Built during my internship (May–July 2026) in the IT Wing at NHAI Headquarters, New Delhi, under the guidance of **Shri Manivasagam, General Manager (IT)**.

---

## 👤 Author

**Harsh Kumar Deshwal**
B.Tech Geoinformatics, Netaji Subhas University of Technology
