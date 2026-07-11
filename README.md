# Todo Kanban App 📋

A full-stack Kanban task management app built with **ASP.NET Core** + **Angular**.

## Tech Stack

**Backend:**
- ASP.NET Core 8 Web API
- Entity Framework Core
- SQL Server
- JWT Authentication

**Frontend:**
- Angular 17+
- Angular CDK (drag & drop)
- Standalone components
- Angular Signals

## Features

- ✅ Kanban board with 4 columns
- ✅ Drag & drop between columns
- ✅ Task progress tracking
- ✅ File/image/link attachments
- ✅ User authentication (JWT + OAuth)
- ✅ Profile management
- ✅ Pin important tasks
- ✅ Search and filter
- ✅ Responsive design

## Setup

### Backend
```bash
cd TodoApi
dotnet restore
dotnet ef database update
dotnet run
```

### Frontend
```bash
cd todo-app
npm install
ng serve
```

## Environment Variables

Copy `appsettings.json` and fill in your values:
- SQL Server connection string
- JWT secret key
