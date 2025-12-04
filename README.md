# Hierarchy Tree App

A full-stack application demonstrating ag-grid SSRM (Server-Side Row Model) with Tree Data, using C# ASP.NET Core backend and Angular frontend with MongoDB.

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     Angular Frontend                         │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │  ag-grid SSRM Tree Data                                 │ │
│  │  - Lazy loading of child nodes                          │ │
│  │  - Server-side filtering on title                       │ │
│  │  - Server-side sorting                                  │ │
│  └─────────────────────────────────────────────────────────┘ │
└──────────────────────────┬──────────────────────────────────┘
                           │ HTTP POST
                           ▼
┌─────────────────────────────────────────────────────────────┐
│                  ASP.NET Core Backend                        │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │  HierarchyController                                    │ │
│  │  POST /api/hierarchy/rows                               │ │
│  │  POST /api/hierarchy/rows/filtered                      │ │
│  └─────────────────────────────────────────────────────────┘ │
└──────────────────────────┬──────────────────────────────────┘
                           │ MongoDB Driver
                           ▼
┌─────────────────────────────────────────────────────────────┐
│                       MongoDB                                │
│  Collection: HierarchyRows                                   │
│  Schema: { Id, parentId, ancestorIds, title, level }        │
└─────────────────────────────────────────────────────────────┘
```

## MongoDB Schema

```javascript
{
  "_id": ObjectId,
  "parentId": ObjectId | null,     // null for root nodes
  "ancestorIds": [ObjectId],       // all ancestor IDs for efficient queries
  "title": String,
  "level": Number                  // 0 = root, 1 = first level child, etc.
}
```

## Prerequisites

- .NET 8 SDK
- Node.js 18+
- MongoDB (local or cloud instance)
- ag-grid Enterprise license (for SSRM Tree Data)

## Backend Setup

```bash
cd Backend
dotnet restore
dotnet run
```

The API will start at `http://localhost:5000`

### API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/hierarchy/rows` | Get rows (supports pagination, groupKeys for tree expansion) |
| POST | `/api/hierarchy/rows/filtered` | Get filtered rows with ancestor visibility |
| POST | `/api/hierarchy/seed` | Seed sample data |

### Request Format

```json
{
  "startRow": 0,
  "endRow": 100,
  "groupKeys": ["parentId1", "parentId2"],
  "filterModel": [
    { "field": "title", "filterType": "text", "type": "contains", "filter": "laptop" }
  ],
  "sortModel": [
    { "colId": "title", "sort": "asc" }
  ]
}
```

## Frontend Setup

```bash
cd Frontend
npm install
ng serve
```

The app will be available at `http://localhost:4200`

## Features

1. **Tree Data Display**: Hierarchical data with expand/collapse
2. **Lazy Loading**: Children loaded on-demand when expanding nodes
3. **Title Filtering**: Server-side text filtering with contains, equals, startsWith, endsWith
4. **Sorting**: Server-side sorting on any column
5. **Pagination**: Efficient loading of large datasets

## Key Implementation Details

### Backend (C#)

- `HierarchyRow` model with `parentId` and `ancestorIds` for efficient tree queries
- `ancestorIds` array enables finding all descendants/ancestors without recursive queries
- Indexes on `parentId` and `ancestorIds` for query performance

### Frontend (Angular)

- `isServerSideGroup` callback determines if a row can be expanded
- `getServerSideGroupKey` provides the key for loading children
- Custom datasource translates ag-grid requests to API format

## Filtering Strategy

When filtering is applied:
1. Find all rows matching the filter
2. Collect all ancestor IDs from matching rows
3. Display root-level ancestors that lead to matches
4. Children are loaded lazily when expanding

This approach shows the path to filtered items while maintaining tree structure.
